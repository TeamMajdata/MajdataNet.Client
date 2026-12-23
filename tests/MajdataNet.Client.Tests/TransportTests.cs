using MajdataNet.Client.Tests.Support;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks the typed result contract, deployment prefixes and ownership.</summary>
    public sealed class TransportTests
    {
        /// <summary>Verifies that the suite runs without serializer reflection or game assembly references.</summary>
        [Fact]
        public void ProtocolUsesGeneratedContractsAndIsIndependentOfTheHost()
        {
            Assert.False(JsonSerializer.IsReflectionEnabledByDefault);
            var library = typeof(MajdataNetClient).Assembly;
            Assert.Equal("MajdataNet.Client", library.GetName().Name);
            var names = library.GetReferencedAssemblies().Select(assembly => assembly.Name).ToArray();
            Assert.Contains("System.Text.Json", names);
            Assert.DoesNotContain("Newtonsoft.Json", names);
            Assert.DoesNotContain(names, name => name!.StartsWith("Unity", StringComparison.Ordinal)
                || name.StartsWith("MajdataPlay", StringComparison.Ordinal)
                || name.StartsWith("WebApplication2", StringComparison.Ordinal)
                || name.StartsWith("MongoDB", StringComparison.Ordinal));
        }

        /// <summary>Checks normalized root addressing, unknown JSON fields and ownership of injected clients.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ServerInfoPreservesPrefixAndDoesNotOwnInjectedClients()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"instance","name":"Private","version":"future"}""");
            var identity = await session.Client.Server.GetInfoAsync();
            Assert.Equal("instance", identity.Value!.Id);
            Assert.Equal("Private", identity.Value.Name);
            Assert.Equal("https://service.invalid/api3/api/", session.Client.ApiRoot.AbsoluteUri);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/info");
            Assert.Equal("service.invalid", request.Uri.Host);
            session.Client.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => session.Client.Server.GetInfoAsync());
            foreach (var (handler, client) in new[]
            {
                (session.Api, session.Http),
                (session.Background, session.BackgroundHttp),
                (session.Downloads, session.DownloadHttp)
            })
            {
                handler.Enqueue(HttpStatusCode.OK);
                using var response = await client.GetAsync("https://other.invalid/");
                Assert.True(response.IsSuccessStatusCode);
            }
        }

        /// <summary>Rejects unsafe or ambiguous API roots before any calls are made.</summary>
        /// <param name="address">The invalid root.</param>
        [Theory]
        [InlineData("../api")]
        [InlineData("file:///api/")]
        [InlineData("https://bad.invalid/path?key=demo")]
        [InlineData("https://bad.invalid/path#anchor")]
        [InlineData("https://user@bad.invalid/")]
        public void InvalidRootsAreRejected(string address)
        {
            var root = new Uri(address, UriKind.RelativeOrAbsolute);
            Assert.Throws<ArgumentException>(() => new MajdataNetClient(root));
        }

        /// <summary>Checks variants of non-success responses without requiring a JSON envelope.</summary>
        /// <param name="body">The optional error content.</param>
        /// <param name="code">The business code when present.</param>
        /// <param name="message">The expected human-readable diagnostic.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(null, null, "Bad Request")]
        [InlineData("invalid payload", null, "invalid payload")]
        [InlineData("40001", 40001, "40001")]
        [InlineData("\"invalid\"", null, "invalid")]
        [InlineData("{\"code\":\"40499\",\"message\":\"old\"}", 40499, "old")]
        [InlineData("{\"code\":null,\"message\":\"none\"}", null, "none")]
        [InlineData("{\"code\":0,\"message\":\"legacy\"}", 0, "legacy")]
        [InlineData("{\"code\":\"-114514\",\"message\":\"failed\"}", -114514, "failed")]
        [InlineData("{\"code\":\"69012\",\"message\":\"future\"}", 69012, "future")]
        [InlineData("{\"code\":\"NotLoggedIn\"}", null, "Bad Request")]
        [InlineData("{\"code\":2147483648}", null, "Bad Request")]
        [InlineData("\"-2147483648\"", int.MinValue, "-2147483648")]
        [InlineData("2147483647", int.MaxValue, "2147483647")]
        [InlineData("{\"title\":\"Invalid\"}", null, "Invalid")]
        [InlineData("<h1>error</h1>", null, "Bad Request")]
        public async Task PreservesErrorVariants(string? body, int? code, string message)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.BadRequest, body);
            var result = await session.Client.Server.GetInfoAsync();
            Assert.False(result.IsSuccess);
            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            Assert.Equal(ApiErrorKind.Http, result.Error!.Kind);
            Assert.Equal((ApiReturnCode?)code, result.Error.Code);
            Assert.Equal(message, result.Error.Message);
            Assert.Null(result.Value);
        }

        /// <summary>Checks validation details remain readable after the underlying response has been released.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PreservesProblemDetails()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.BadRequest, """
                {"title":"Validation","status":400,"detail":"invalid id",
                 "errors":{"ChartId":["required","invalid"],"ignored":42}}
                """, "application/problem+json");
            var result = await session.Client.Server.GetInfoAsync();
            Assert.Equal("invalid id", result.Error!.Message);
            Assert.Equal(new[] { "required", "invalid" }, result.Error.ValidationErrors!["ChartId"]);
            Assert.False(result.Error.ValidationErrors.ContainsKey("ignored"));
            Assert.Null(result.Error.Code);
        }

        /// <summary>Checks null, malformed or unexpected successful responses are explicit protocol failures.</summary>
        /// <param name="status">The received HTTP status.</param>
        /// <param name="body">The unusable payload.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(200, "null")]
        [InlineData(200, "")]
        [InlineData(200, "{not-json")]
        [InlineData(200, "[]")]
        [InlineData(204, null)]
        [InlineData(202, "{}")]
        public async Task RejectsUnusableSuccessBodies(int status, string? body)
        {
            using var session = new TestSession();
            session.Api.Enqueue((HttpStatusCode)status, body);
            var result = await session.Client.Server.GetInfoAsync();
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.Equal((HttpStatusCode)status, result.StatusCode);
            Assert.Null(result.Value);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Checks caller cancellation, timeouts and connection failures separately.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CancellationIsNeverAnHttpDenial()
        {
            using var session = new TestSession();
            var canceled = new CancellationToken(true);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => session.Client.Server.GetInfoAsync(canceled));
            Assert.Empty(session.Api.Requests);
            session.Api.Respond = (_, _) => throw new TaskCanceledException("transport timeout");
            var timeout = await session.Client.Server.GetInfoAsync();
            Assert.Equal(ApiErrorKind.Timeout, timeout.Error!.Kind);
            Assert.Null(timeout.StatusCode);
            Assert.Null(timeout.Error.Code);
            session.Api.Respond = (_, _) => throw new HttpRequestException("not for diagnostics");
            var unavailable = await session.Client.Server.GetInfoAsync();
            Assert.Equal(ApiErrorKind.Transport, unavailable.Error!.Kind);
            Assert.DoesNotContain("not for diagnostics", unavailable.Error.Message);
            Assert.Null(unavailable.StatusCode);
            Assert.False(unavailable.Error.OutcomeUnknown);
        }

        /// <summary>Checks content ownership on JSON success and error responses.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task BufferedResponsesAreReleasedOnEveryPath()
        {
            using var session = new TestSession();
            foreach (var status in new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest })
            {
                var stream = new MemoryStream("{}"u8.ToArray());
                session.Api.Enqueue(status).Content = new StreamContent(stream);
                await session.Client.Server.GetInfoAsync();
                Assert.False(stream.CanRead);
            }
        }
    }
}
