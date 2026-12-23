using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies raw settings text, byte limits and result handling.</summary>
    public sealed class SettingsTests
    {
        /// <summary>Checks that empty and primitive documents retain their original representation.</summary>
        /// <param name="text">The service's document text.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("{}")]
        [InlineData("null")]
        [InlineData("42")]
        [InlineData(" \r\n{\"速度\": 7}\t")]
        [InlineData("\"some text\"")]
        public async Task RawTextRoundTripsWithoutDoubleEncoding(string text)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, text, "text/plain");
            var receipt = Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
            session.Api.Enqueue(HttpStatusCode.OK, $$"""{"username":"p","userSettingJson":"{{receipt}}"}""");
            var read = await session.Client.Settings.GetRawAsync();
            Assert.Equal(text, read.Value);
            Assert.Equal("text/plain", session.Api.Single(HttpMethod.Get, "/api3/api/account/gamesetting").Accept);
            var saved = await session.Client.Settings.SaveRawAsync(text);
            Assert.Equal("p", saved.Value!.Username);
            Assert.Equal(receipt, saved.Value.UserSettingJson);
            var write = session.Api.Requests[1];
            Assert.Equal(HttpMethod.Post, write.Method);
            Assert.Equal("/api3/api/account/gamesetting", write.Uri.PathAndQuery);
            Assert.Equal("application/json", write.MediaType);
            Assert.Equal(text, write.Body);
        }

        /// <summary>Checks exact byte limits, including non-ASCII input shorter than the character limit.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LimitIsMeasuredInUtf8Bytes()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"username":"p","userSettingJson":"e30="}""");
            var json = "\"" + new string('x', SettingsApi.MaxDocumentBytes - 2) + "\"";
            Assert.True((await session.Client.Settings.SaveRawAsync(json)).IsSuccess);
            await Assert.ThrowsAsync<ArgumentException>(() => session.Client.Settings.SaveRawAsync(json + " "));
            await Assert.ThrowsAsync<ArgumentException>(() => session.Client.Settings.SaveRawAsync(new string('谱', 350000)));
            await Assert.ThrowsAsync<ArgumentException>(() => session.Client.Settings.SaveRawAsync(" "));
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Checks failures never become an empty remote document.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DenialAndMalformedTextAreFailures()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Unauthorized, """{"code":60000}""");
            session.Api.Enqueue(HttpStatusCode.OK).Content = new ByteArrayContent([0xc0, 0xaf]);
            var result = await session.Client.Settings.GetRawAsync();
            Assert.Null(result.Value);
            Assert.Equal(ApiReturnCode.NotLoggedIn, result.Error!.Code);
            var malformed = await session.Client.Settings.GetRawAsync();
            Assert.Equal(ApiErrorKind.InvalidResponse, malformed.Error!.Kind);
        }
    }
}
