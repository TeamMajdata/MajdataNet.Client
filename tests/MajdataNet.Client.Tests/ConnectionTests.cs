using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies account icon streaming, cabinet authorization and server connectivity.</summary>
    public sealed class ConnectionTests
    {
        /// <summary>Verifies GET account/icon and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task AccountIconEscapesTheNameAndStreamsTheResponse()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "avatar", "image/jpeg");

            var result = await session.Client.Files.OpenAccountIconAsync("a+b");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/account/icon?username=a%2Bb");
            Assert.Null(request.Body);
            using var download = result.Value!;
            Assert.Equal((int)'a', download.Content.ReadByte());
        }

        /// <summary>Verifies POST machine/unregister and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UnregisterHasNoPayload()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);

            var result = await session.Client.Machine.UnregisterAsync();

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/machine/unregister");
            Assert.Null(request.Body);
        }

        /// <summary>Verifies GET machine/auth/info and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task AuthorizationInfoPreservesTheGranteeAndMachineAddress()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"grantee":"machine","granteeInfo":{"name":"cabinet","remoteIP":"192.0.2.2"}}
                """);

            var result = await session.Client.Machine.GetAuthorizationInfoAsync("a+/=");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/machine/auth/info?auth-id=a%2B%2F%3D");
            Assert.Null(request.Body);
            Assert.Equal("machine", result.Value!.Grantee);
            Assert.Equal("192.0.2.2", result.Value.GranteeInfo.RemoteIp);
        }

        /// <summary>Verifies POST machine/auth/permit and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PermitDistinguishesANewGrantByStatus()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);

            var result = await session.Client.Machine.PermitAuthorizationAsync("a+/=");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/machine/auth/permit?auth-id=a%2B%2F%3D");
            Assert.Null(request.Body);
        }

        /// <summary>Verifies GET Ping and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PingReadsTheServiceStatus()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":114514,\"message\":\"Pong\"}");

            var result = await session.Client.Server.PingAsync();

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/Ping");
            Assert.Null(request.Body);
            Assert.Equal("Pong", result.Value!.Message);
            Assert.Equal(ApiReturnCode.Success, result.Value.Code);
        }
    }
}
