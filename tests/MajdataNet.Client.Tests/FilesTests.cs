using MajdataNet.Client.Tests.Support;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks file route construction, anonymous transfer redirects and stream ownership.</summary>
    public sealed class FilesTests
    {
        /// <summary>Checks addresses for integration with an existing file cache.</summary>
        [Fact]
        public void UriMethodsDoNotPerformIo()
        {
            using var session = new TestSession();
            var id = TestSession.ChartId;
            var files = session.Client.Files;
            var root = $"https://service.invalid/api3/api/maichart/{id:D}/";
            Assert.Equal(root + "chart", files.GetChartUri(id).AbsoluteUri);
            Assert.Equal(root + "chart?intent=download", files.GetChartUri(id, true).AbsoluteUri);
            Assert.Equal(root + "image", files.GetImageUri(id).AbsoluteUri);
            Assert.Equal(root + "image?fullImage=true", files.GetImageUri(id, true).AbsoluteUri);
            Assert.Equal(root + "track", files.GetTrackUri(id).AbsoluteUri);
            Assert.Equal(root + "video", files.GetVideoUri(id).AbsoluteUri);
            Assert.Equal("/api3/api/avatar/ab%2Fc%3F%23%20x", files.GetAvatarUri("ab/c?# x").PathAndQuery);
            Assert.Throws<ArgumentException>(() => files.GetAvatarUri(".."));
            Assert.Throws<ArgumentException>(() => files.GetAvatarUri(" "));
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Checks all five real file GETs and stream disposal using a redirect with a public location.</summary>
        /// <param name="name">Resource routing case.</param>
        /// <param name="path">Expected request path relative to the API root.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("avatar", "avatar/entry")]
        [InlineData("chart", "maichart/{id}/chart")]
        [InlineData("download", "maichart/{id}/chart?intent=download")]
        [InlineData("track", "maichart/{id}/track")]
        [InlineData("image", "maichart/{id}/image?fullImage=true")]
        [InlineData("video", "maichart/{id}/video")]
        public async Task DownloadsUseTheCorrectEndpointAndReleaseStreams(string name, string path)
        {
            using var session = new TestSession();
            session.Http.DefaultRequestHeaders.Add("Cookie", "test-session=synthetic");
            var location = new Uri("https://assets.invalid/store/resource");
            var redirect = session.Api.Enqueue(HttpStatusCode.Redirect);
            redirect.Headers.Location = location;
            const string Hash = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
            redirect.Headers.Add("hash", Hash);
            var source = new MemoryStream([10, 20, 30], false);
            var content = new StreamContent(source);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            session.Downloads.Enqueue(HttpStatusCode.OK).Content = content;
            var files = session.Client.Files;
            var id = TestSession.ChartId;
            var result = await (name switch
            {
                "avatar" => files.OpenAvatarAsync("entry"),
                "chart" => files.OpenChartAsync(id),
                "download" => files.OpenChartAsync(id, true),
                "track" => files.OpenTrackAsync(id),
                "image" => files.OpenImageAsync(id, true),
                "video" => files.OpenVideoAsync(id),
                _ => throw new ArgumentException("Unknown case.", nameof(name))
            });
            var api = session.Api.Single(HttpMethod.Get, "/api3/api/" + path.Replace("{id}", id.ToString("D"), StringComparison.Ordinal));
            Assert.True(api.HasSessionHeaders);
            var transfer = session.Downloads.Single(HttpMethod.Get, "/store/resource");
            Assert.Equal(location, transfer.Uri);
            Assert.False(transfer.HasSessionHeaders);
            Assert.True(result.TryGetValue(out var download));
            using (download)
            {
                Assert.Equal(0, source.Position);
                Assert.Equal(3, download.ContentLength);
                Assert.Equal("application/octet-stream", download.ContentType);
                Assert.Equal(Hash, download.Sha256Base64);
                Assert.Equal(10, download.Content.ReadByte());
            }
            Assert.False(source.CanRead);
        }

        /// <summary>Checks range forwarding and the actual returned content interval.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RangeSurvivesRedirects()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Redirect).Headers.Location = new Uri("https://store.invalid/music");
            session.Downloads.Enqueue(HttpStatusCode.TemporaryRedirect).Headers.Location = new Uri("/final", UriKind.Relative);
            var last = session.Downloads.Enqueue(HttpStatusCode.PartialContent);
            last.Content = new ByteArrayContent([1, 2]);
            last.Content.Headers.ContentRange = new ContentRangeHeaderValue(5, 6, 7);
            var result = await session.Client.Files.OpenTrackAsync(TestSession.ChartId, new RangeHeaderValue(5, null));
            using var download = result.Value!;
            Assert.Equal(HttpStatusCode.PartialContent, result.StatusCode);
            Assert.Equal("bytes 5-6/7", download.ContentRange!.ToString());
            Assert.Equal("bytes=5-", Assert.Single(session.Api.Requests).Range);
            Assert.All(session.Downloads.Requests, request => Assert.Equal("bytes=5-", request.Range));
            Assert.Equal("https://store.invalid/final", session.Downloads.Requests[1].Uri.AbsoluteUri);
        }

        /// <summary>Checks a direct response from a handler that already followed a redirect.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DirectBodyStaysReadableUntilDisposed()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK).Content = new ByteArrayContent([1, 2, 3]);
            var result = await session.Client.Files.OpenVideoAsync(TestSession.ChartId);
            using var download = result.Value!;
            Assert.Null(download.Sha256Base64);
            Assert.Equal(1, download.Content.ReadByte());
            Assert.Empty(session.Downloads.Requests);
        }

        /// <summary>Checks missing, unsupported and insecure redirect targets.</summary>
        /// <param name="destination">A redirect location, or null if absent.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData("http://assets.invalid/insecure")]
        [InlineData("file:///some-file")]
        [InlineData("https://name@assets.invalid/path")]
        public async Task RejectsUnusableRedirects(string? destination)
        {
            using var session = new TestSession();
            var redirect = session.Api.Enqueue(HttpStatusCode.Redirect);
            redirect.Headers.Location = destination is null ? null : new Uri(destination);
            var result = await session.Client.Files.OpenAvatarAsync("default");
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.Empty(session.Downloads.Requests);
        }

        /// <summary>Checks the redirect cap and that a counted chart GET is never replayed.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RedirectLoopIsBounded()
        {
            using var session = new TestSession();
            var location = new Uri("https://assets.invalid/again");
            session.Api.Enqueue(HttpStatusCode.Redirect).Headers.Location = location;
            for (var i = 0; i < 5; i++)
            {
                session.Downloads.Enqueue(HttpStatusCode.Redirect).Headers.Location = location;
            }
            var result = await session.Client.Files.OpenChartAsync(TestSession.ChartId);
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.Single(session.Api.Requests);
            Assert.Equal(5, session.Downloads.Requests.Length);
        }

        /// <summary>Checks service and bucket failures preserve the actual status.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ErrorsDoNotBecomeEmptyFiles()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NotFound);
            session.Api.Enqueue(HttpStatusCode.Redirect).Headers.Location = new Uri("https://assets.invalid/image");
            session.Downloads.Enqueue(HttpStatusCode.RequestedRangeNotSatisfiable, """{"code":40000}""");
            session.Api.Enqueue(HttpStatusCode.NoContent);
            var missing = await session.Client.Files.OpenAvatarAsync("missing");
            var invalidRange = await session.Client.Files.OpenImageAsync(TestSession.ChartId, range: new RangeHeaderValue(8, null));
            var malformed = await session.Client.Files.OpenChartAsync(TestSession.ChartId);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Null(missing.Value);
            Assert.Equal(HttpStatusCode.RequestedRangeNotSatisfiable, invalidRange.StatusCode);
            Assert.Equal(ApiReturnCode.InvalidValue, invalidRange.Error!.Code);
            Assert.Equal(ApiErrorKind.InvalidResponse, malformed.Error!.Kind);
        }

        /// <summary>Checks cancellation during transfer to a public resource and transport failures.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task StreamRequestsRespectCancellationAndFailures()
        {
            using var session = new TestSession();
            using var cancellation = new CancellationTokenSource();
            session.Api.Enqueue(HttpStatusCode.Redirect).Headers.Location = new Uri("https://assets.invalid/video");
            session.Downloads.Respond = (_, token) =>
            {
                cancellation.Cancel();
                token.ThrowIfCancellationRequested();
                throw new InvalidOperationException("Missing cancellation token.");
            };
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                session.Client.Files.OpenVideoAsync(TestSession.ChartId, cancellationToken: cancellation.Token));
            session.Api.Respond = (_, _) => throw new HttpRequestException("offline");
            var failed = await session.Client.Files.OpenTrackAsync(TestSession.ChartId);
            Assert.Equal(ApiErrorKind.Transport, failed.Error!.Kind);
        }
    }
}
