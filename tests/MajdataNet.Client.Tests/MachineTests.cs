using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Covers registration and the one-use QR authorization protocol.</summary>
    public sealed class MachineTests
    {
        /// <summary>Checks the cabinet shape and that the host controls the user agent.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RegisterUsesJsonAndTheExistingSender()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"session-id","name":"Cabinet","place":"unknown","description":"room","remoteIP":"127.0.0.1"}
                """);
            var result = await session.Client.Machine.RegisterAsync("Cabinet", "room");
            Assert.Equal("session-id", result.Value!.Id);
            Assert.Equal("127.0.0.1", result.Value.RemoteIp);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/machine/register");
            Assert.Equal("TestHost/1.0", request.UserAgent);
            Assert.Equal("application/json", request.MediaType);
            using var body = JsonDocument.Parse(request.Body!);
            Assert.Equal("Cabinet", body.RootElement.GetProperty("name").GetString());
            Assert.Equal("room", body.RootElement.GetProperty("description").GetString());
        }

        /// <summary>Checks cabinet lookup by cookie and by explicit machine ID.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InfoKeepsMissingRegistrationDistinct()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NotFound, """{"code":-114514,"message":"missing"}""");
            session.Api.Enqueue(HttpStatusCode.OK, """{"name":"another"}""");
            var missing = await session.Client.Machine.GetInfoAsync();
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Equal(ApiReturnCode.Error, missing.Error!.Code);
            session.Api.Single(HttpMethod.Get, "/api3/api/machine/info");
            var another = await session.Client.Machine.GetInfoAsync("111111111111111111111111");
            Assert.Equal("another", another.Value!.Name);
            Assert.Equal("?machine-id=111111111111111111111111", session.Api.Requests[1].Uri.Query);
        }

        /// <summary>Checks the 201 body and the server-provided QR address.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RequestAuthorizationPreservesLocation()
        {
            using var session = new TestSession();
            var location = new Uri("https://qr.invalid/approve?id=opaque");
            var reply = session.Api.Enqueue(HttpStatusCode.Created, """{"requestId":"opaque"}""");
            reply.Headers.Location = location;
            var result = await session.Client.Machine.RequestAuthorizationAsync();
            Assert.Equal(location, result.Location);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            Assert.Equal("opaque", result.Value!.RequestId);
            Assert.Null(session.Api.Single(HttpMethod.Post, "/api3/api/machine/auth/request").Body);
        }

        /// <summary>Checks missing grant metadata and an unexpected success status.</summary>
        /// <param name="status">The response status.</param>
        /// <param name="body">The received JSON.</param>
        /// <param name="hasLocation">Whether the location header is present.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(200, "{\"requestId\":\"r\"}", true)]
        [InlineData(201, "{\"requestId\":\"r\"}", false)]
        [InlineData(201, "{}", true)]
        [InlineData(201, "{\"requestId\":\"\"}", true)]
        public async Task RequestRequiresAnIdAndLocation(int status, string body, bool hasLocation)
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue((HttpStatusCode)status, body);
            if (hasLocation)
            {
                response.Headers.Location = new Uri("https://qr.invalid/");
            }
            var result = await session.Client.Machine.RequestAuthorizationAsync();
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.True(result.Error.OutcomeUnknown);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Checks separate pending, granted and consumed polls with opaque query values.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PollsExactlyOnceForEachCall()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Accepted);
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"token":"00112233-4444-5555-6666-777788889999","userInfo":{"username":"player","avatarId":null}}
                """);
            session.Api.Enqueue(HttpStatusCode.NotFound);
            const string Id = "a+b/=&?";
            var pending = await session.Client.Machine.CheckAuthorizationAsync(Id);
            Assert.Equal(HttpStatusCode.Accepted, pending.StatusCode);
            Assert.True(pending.Value!.IsPending);
            Assert.Null(pending.Value.Token);
            Assert.Single(session.Api.Requests);

            var granted = await session.Client.Machine.CheckAuthorizationAsync(Id);
            Assert.False(granted.Value!.IsPending);
            Assert.Equal("player", granted.Value.UserInfo!.Username);
            Assert.Equal(Guid.Parse("00112233-4444-5555-6666-777788889999"), granted.Value.Token);
            var consumed = await session.Client.Machine.CheckAuthorizationAsync(Id);
            Assert.Equal(HttpStatusCode.NotFound, consumed.StatusCode);
            Assert.Null(consumed.Value);
            Assert.Equal(3, session.Api.Requests.Length);
            Assert.All(session.Api.Requests, request =>
            {
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal("/api3/api/machine/auth/check?auth-id=a%2Bb%2F%3D%26%3F", request.Uri.PathAndQuery);
            });
        }

        /// <summary>Checks that a malformed or lost grant is never treated as pending or automatically polled again.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CheckAuthorizationDoesNotRetryAmbiguousGrants()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{}");
            var invalid = await session.Client.Machine.CheckAuthorizationAsync("r");
            Assert.Equal(ApiErrorKind.InvalidResponse, invalid.Error!.Kind);
            Assert.True(invalid.Error.OutcomeUnknown);
            session.Api.Respond = (_, _) => throw new HttpRequestException("synthetic");
            var lost = await session.Client.Machine.CheckAuthorizationAsync("r");
            Assert.True(lost.Error!.OutcomeUnknown);
            Assert.Equal(2, session.Api.Requests.Length);
        }

        /// <summary>Checks the bodyless revoke operation and its encoded identifier.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RevokeAcceptsEmptyOk()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            var result = await session.Client.Machine.RevokeAuthorizationAsync("q/+=&");
            Assert.True(result.IsSuccess);
            Assert.Null(session.Api.Single(HttpMethod.Post, "/api3/api/machine/auth/revoke?auth-id=q%2F%2B%3D%26").Body);
        }

        /// <summary>Checks locally invalid identifiers do not start a request.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EmptyMachineFieldsAreRejected()
        {
            using var session = new TestSession();
            var machine = session.Client.Machine;
            await Assert.ThrowsAsync<ArgumentException>(() => machine.RegisterAsync(" "));
            await Assert.ThrowsAsync<ArgumentException>(() => machine.GetInfoAsync(""));
            await Assert.ThrowsAsync<ArgumentException>(() => machine.CheckAuthorizationAsync(""));
            await Assert.ThrowsAsync<ArgumentException>(() => machine.RevokeAuthorizationAsync(" "));
            Assert.Empty(session.Api.Requests);
        }
    }
}
