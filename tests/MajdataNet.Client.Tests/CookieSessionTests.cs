using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Runs the real default HTTP handlers against an ephemeral loopback server.</summary>
    public sealed class CookieSessionTests
    {
        /// <summary>Checks that two accounts at one origin remain separate and that cabinet state survives user logout.</summary>
        /// <returns>The completed loopback test.</returns>
        [Fact]
        public async Task CookieScopesAreIsolatedAndPublicDownloadsAreAnonymous()
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            await using var server = builder.Build();
            server.Urls.Add("http://127.0.0.1:0");
            server.MapPost("/proxy/api/machine/register", async context =>
            {
                context.Response.Cookies.Append("machine-token", "cabinet");
                context.Response.Cookies.Append("machine-id", "machine");
                await context.Response.WriteAsync("""{"name":"cabinet","id":"session"}""");
            });
            server.MapGet("/proxy/api/machine/info", async context =>
            {
                if (context.Request.Cookies["machine-token"] != "cabinet" || context.Request.Cookies["machine-id"] != "machine")
                {
                    context.Response.StatusCode = 404;
                    return;
                }
                await context.Response.WriteAsync("""{"name":"cabinet"}""");
            });
            server.MapPost("/proxy/api/account/Login", async context =>
            {
                var form = await context.Request.ReadFormAsync();
                if (form["username"] != "player" || form["password"] != "sample-value")
                {
                    context.Response.StatusCode = 401;
                    return;
                }
                context.Response.Cookies.Append("token", "user");
                await context.Response.WriteAsync("""{"code":114514}""");
            });
            server.MapGet("/proxy/api/account/profile", async context =>
            {
                if (context.Request.Cookies["token"] != "user")
                {
                    context.Response.StatusCode = 401;
                    return;
                }
                await context.Response.WriteAsync("""{"username":"player"}""");
            });
            server.MapGet("/proxy/api/recommend/feed", async context =>
            {
                if (context.Request.Cookies["token"] != "user")
                {
                    context.Response.StatusCode = 401;
                    return;
                }
                await context.Response.WriteAsync("[]");
            });
            server.MapPost("/proxy/api/account/logout", async context =>
            {
                context.Response.Cookies.Delete("token");
                await context.Response.WriteAsync("""{"code":114514}""");
            });
            server.MapGet("/proxy/api/maichart/{chartId}/track", context =>
            {
                context.Response.Headers["hash"] = "AA==";
                context.Response.Redirect("/public/track");
                return Task.CompletedTask;
            });
            server.MapGet("/public/track", async context =>
            {
                if (context.Request.Headers.ContainsKey("Cookie") || context.Request.Headers.ContainsKey("Authorization"))
                {
                    context.Response.StatusCode = 403;
                    return;
                }
                await context.Response.WriteAsync("sound");
            });
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var token = deadline.Token;
            await server.StartAsync(token);
            var root = new Uri(Assert.Single(server.Urls) + "/proxy/api/");
            using var first = new MajdataNetClient(root);
            using var second = new MajdataNetClient(root);

            Assert.True((await first.Machine.RegisterAsync("cabinet", cancellationToken: token)).IsSuccess);
            Assert.True((await first.Account.LoginAsync(new LoginRequest("player", "sample-value"), token)).IsSuccess);
            Assert.Equal("player", (await first.Account.GetProfileAsync(token)).Value!.Username);
            Assert.Equal(HttpStatusCode.Unauthorized, (await second.Account.GetProfileAsync(token)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await second.Machine.GetInfoAsync(token)).StatusCode);
            Assert.True((await first.Recommendations.GetFeedAsync(cancellationToken: token)).IsSuccess);
            var file = await first.Files.OpenTrackAsync(TestSession.ChartId, cancellationToken: token);
            Assert.True(file.TryGetValue(out var stream));
            using (stream)
            {
                Assert.Equal("AA==", stream.Sha256Base64);
                Assert.Equal((int)'s', stream.Content.ReadByte());
            }
            Assert.True((await first.Account.LogoutAsync(token)).IsSuccess);
            Assert.Equal(HttpStatusCode.Unauthorized, (await first.Account.GetProfileAsync(token)).StatusCode);
            Assert.True((await first.Machine.GetInfoAsync(token)).IsSuccess);
            await server.StopAsync(token);
        }
    }
}
