using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.IO.Pipelines;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Exercises network behavior that an in-memory recording handler cannot reproduce.</summary>
    public sealed class WorkflowLoopbackTests
    {
        /// <summary>Uses the default cookie handler and two simultaneous requests with distinct verification headers.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvitationCookiesStayInTheirSessionAndHeadersStayOnTheirRequests()
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            await using var server = builder.Build();
            server.Urls.Add("http://127.0.0.1:0");
            server.MapGet("/proxy/api/maichart/{id}/coauthors", async context =>
            {
                context.Response.Cookies.Append("verification", "synthetic", new CookieOptions { Path = "/proxy/api/" });
                await context.Response.WriteAsync("""{"csrfToken":"invite","entries":[]}""");
            });
            server.MapGet("/proxy/api/maichart/{id}/transfer", async context =>
            {
                await context.Response.WriteAsync("""{"csrfToken":"transfer","pending":null}""");
            });
            server.MapPost("/proxy/api/maichart/{id}/{operation}", async context =>
            {
                var transfer = context.Request.RouteValues["operation"]?.ToString() == "transfer";
                var expected = transfer ? "transfer" : "invite";
                if (context.Request.Cookies["verification"] != "synthetic"
                    || context.Request.Headers["RequestVerificationToken"] != expected)
                {
                    context.Response.StatusCode = 403;
                    return;
                }
                using var json = await JsonDocument.ParseAsync(context.Request.Body);
                if (json.RootElement.GetProperty("userId").GetString() != Samples.Id
                    || json.RootElement.TryGetProperty("keepOriginalOwnerAsCoauthor", out _) != transfer)
                {
                    context.Response.StatusCode = 400;
                    return;
                }
                context.Response.StatusCode = transfer ? 200 : 201;
                await context.Response.WriteAsync("""{"eventId":"22222222-2222-4222-8222-222222222222"}""");
            });
            server.MapGet("/proxy/api/Ping", async context =>
            {
                if (context.Request.Headers.ContainsKey("RequestVerificationToken"))
                {
                    context.Response.StatusCode = 400;
                    return;
                }
                await context.Response.WriteAsync("""{"code":114514,"message":"Pong"}""");
            });

            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var token = deadline.Token;
            await server.StartAsync(token);
            var root = new Uri(Assert.Single(server.Urls) + "/proxy/api/");
            using var owner = new MajdataNetClient(root);
            using var separateSession = new MajdataNetClient(root);
            var chart = TestSession.ChartId;
            var credits = await owner.Coauthors.ListAsync(chart, token);
            var offer = await owner.ChartTransfers.GetAsync(chart, token);
            Assert.Null(offer.Value!.Pending);
            var header = credits.Value!.CsrfToken;
            var other = await separateSession.Coauthors.InviteAsync(chart, Samples.Id, header, token);
            Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);

            var requests = await Task.WhenAll(
                owner.Coauthors.InviteAsync(chart, Samples.Id, header, token),
                owner.ChartTransfers.OfferAsync(chart, Samples.Id, true, offer.Value.CsrfToken, token));
            Assert.Equal(HttpStatusCode.Created, requests[0].StatusCode);
            Assert.Equal(HttpStatusCode.OK, requests[1].StatusCode);
            Assert.All(requests, result => Assert.Equal(Samples.InvitationId, result.Value!.EventId));
            Assert.Equal("Pong", (await owner.Server.PingAsync(token)).Value!.Message);
            await server.StopAsync(token);
        }

        /// <summary>Checks unseekable uploads and DELETE form data using the ASP.NET Core form reader.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task MultipartAndDeleteFormsBindOnARealHttpConnection()
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            await using var server = builder.Build();
            server.Urls.Add("http://127.0.0.1:0");
            server.MapPost("/proxy/api/maichart/upload", async context =>
            {
                var form = await context.Request.ReadFormAsync();
                var parts = form.Files.GetFiles("formfiles");
                if (parts.Count != 3 || parts[0].FileName != "maidata.txt" || parts[0].Length != 2
                    || parts[1].FileName != "bg.jpg" || parts[1].Length != 3
                    || parts[2].FileName != "track.mp3" || parts[2].Length != 4)
                {
                    context.Response.StatusCode = 400;
                    return;
                }
                context.Response.ContentType = "text/plain";
                await context.Response.WriteAsync("上传成功！");
            });
            server.MapDelete("/proxy/api/maichart/{id}/interact", async context =>
            {
                var form = await context.Request.ReadFormAsync();
                if (form["type"] != "comment" || form["comment-id"] != Samples.Id)
                {
                    context.Response.StatusCode = 400;
                }
            });
            server.MapMethods("/proxy/api/maichart/{id}/tags", ["PATCH"], async context =>
            {
                using var json = await JsonDocument.ParseAsync(context.Request.Body);
                if (json.RootElement.GetProperty("add")[0].GetString() != "new")
                {
                    context.Response.StatusCode = 400;
                    return;
                }
                await context.Response.WriteAsync("""["new"]""");
            });

            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var token = deadline.Token;
            await server.StartAsync(token);
            using var client = new MajdataNetClient(new Uri(Assert.Single(server.Urls) + "/proxy/api/"));
            var pipe = new Pipe();
            await pipe.Writer.WriteAsync(new byte[] { 65, 66 }, token);
            await pipe.Writer.CompleteAsync();
            using var chart = pipe.Reader.AsStream();
            using var cover = new MemoryStream(new byte[] { 0, 1, 2, 3 });
            cover.Position = 1;
            using var track = new MemoryStream(new byte[] { 1, 2, 3, 4 });
            Assert.False(chart.CanSeek);
            var files = new ChartUpload(new UploadFile("maidata.txt", chart), new UploadFile("bg.jpg", cover),
                new UploadFile("track.mp3", track));

            var uploaded = await client.Charts.UploadAsync(files, token);
            Assert.Equal("上传成功！", uploaded.Value);
            Assert.True(chart.CanRead && cover.CanRead && track.CanRead);
            var removed = await client.Interactions.DeleteLegacyAsync(TestSession.ChartId, InteractionType.Comment, Samples.Id, token);
            Assert.True(removed.IsSuccess);
            var patched = await client.Charts.PatchTagsAsync(TestSession.ChartId, new TagChanges { Add = ["new"] }, token);
            Assert.Equal("new", Assert.Single(patched.Value!));
            await server.StopAsync(token);
        }
    }
}
