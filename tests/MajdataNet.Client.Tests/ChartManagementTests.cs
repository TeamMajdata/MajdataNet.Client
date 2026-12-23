using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks catalog details, related songs, uploads, deletion and both tag collections.</summary>
    public sealed class ChartManagementTests
    {
        /// <summary>Verifies GET maichart/hash-status and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task HashStatusDistinguishesHistoryFromExistence()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"hash":"u/+9gjE3eW1Xv+7aHzaQ0w==","exists":true,"hasHistoricalInteract":true,"hasHistoricalScores":false,
                "chart":{"id":"11111111-1111-4111-8111-111111111111","title":"Music"}}
                """);

            var result = await session.Client.Charts.GetHashStatusAsync(Samples.Hash);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maichart/hash-status?hash=u%2F%2B9gjE3eW1Xv%2B7aHzaQ0w%3D%3D");
            Assert.Null(request.Body);
            Assert.True(result.Value!.Exists);
            Assert.True(result.Value.HasHistoricalInteract);
            Assert.False(result.Value.HasHistoricalScores);
            Assert.Equal(TestSession.ChartId, result.Value.Chart!.Id);
        }

        /// <summary>Verifies GET maichart/{chartId}/radar and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RadarPreservesOrderAndUnavailableMeasurements()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"featureOrder":["peak","note","fitted_constant"],"feature":{"note":null,"peak":150.25,
                "fitted_constant":13.9}}
                """);

            var result = await session.Client.Charts.GetRadarAsync(TestSession.ChartId, 6);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/radar?chartLevel=6");
            Assert.Null(request.Body);
            Assert.Equal("peak", result.Value!.FeatureOrder[0]);
            Assert.Null(result.Value.Feature["note"]);
            Assert.Equal(13.9, result.Value.Feature["fitted_constant"]);
        }

        /// <summary>Verifies GET maichart/{chartId}/summary and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SummaryReadsThePublishedCoauthors()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"11111111-1111-4111-8111-111111111111","title":"Example","coauthors":[{"id":"0123456789abcdef01234567",
                "username":"demo","nickname":"Blue","avatarId":"default"}]}
                """);

            var result = await session.Client.Charts.GetSummaryAsync(TestSession.ChartId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/summary");
            Assert.Null(request.Body);
            Assert.Equal("default", Assert.Single(result.Value!.Coauthors!).AvatarId);
        }

        /// <summary>Verifies POST maichart/delete and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DeleteChartSendsAnIdentifierInTheQuery()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);

            var result = await session.Client.Charts.DeleteAsync(TestSession.ChartId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post,
                "/api3/api/maichart/delete?chartId=11111111-1111-4111-8111-111111111111");
            Assert.Null(request.Body);
        }

        /// <summary>Verifies POST maichart/upload and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UploadUsesOneFieldForAllFileRolesAndReturnsText()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "上传成功！", "text/plain");
            using var chartStream = new MemoryStream(new byte[] { 65 });
            using var image = new MemoryStream(new byte[] { 66 });
            using var track = new MemoryStream(new byte[] { 67 });
            using var video = new MemoryStream(new byte[] { 68 });
            var upload = new ChartUpload(
                new UploadFile("maidata.txt", chartStream, "text/plain"),
                new UploadFile("bg.png", image, "image/png"),
                new UploadFile("track.mp3", track, "audio/mpeg"),
                new UploadFile("pv.mp4", video, "video/mp4"));

            var result = await session.Client.Charts.UploadAsync(upload);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maichart/upload");
            Assert.Equal("multipart/form-data", request.MediaType);
            Assert.NotNull(request.Body);
            var parts = request.Body.Replace("\"", string.Empty, StringComparison.Ordinal);
            Assert.Equal("上传成功！", result.Value);
            Assert.Equal(4, parts.Split("name=formfiles;").Length - 1);
            Assert.Contains("name=formfiles; filename=maidata.txt", parts);
            Assert.Contains("name=formfiles; filename=bg.png", parts);
            Assert.Contains("name=formfiles; filename=track.mp3", parts);
            Assert.Contains("name=formfiles; filename=pv.mp4", parts);
            Assert.True(chartStream.CanRead && image.CanRead && track.CanRead && video.CanRead);
        }

        /// <summary>Verifies PUT maichart/{chartId}/tags and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EmptyReplacementClearsTheUploaderTags()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");

            var result = await session.Client.Charts.ReplaceTagsAsync(TestSession.ChartId, Array.Empty<string>());

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/tags");
            request.AssertJson("""[]""");
            Assert.Empty(result.Value!);
        }

        /// <summary>Verifies PATCH maichart/{chartId}/tags and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UploaderPatchSendsBothOperations()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[\"new\"]");
            var changes = new TagChanges
            {
                Add = new[] { "new" },
                Remove = new[] { "old" }
            };

            var result = await session.Client.Charts.PatchTagsAsync(TestSession.ChartId, changes);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Patch, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/tags");
            request.AssertJson("""{"add":["new"],"remove":["old"]}""");
            Assert.Equal("new", Assert.Single(result.Value!));
        }

        /// <summary>Verifies PUT maichart/{chartId}/publictags and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReplacingCommunityTagsPreservesOrder()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[\"b\",\"a\"]");

            var result = await session.Client.Charts.ReplacePublicTagsAsync(TestSession.ChartId, new[] { "b", "a" });

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/publictags");
            request.AssertJson("""["b","a"]""");
            Assert.Equal(new[] { "b", "a" }, result.Value);
        }

        /// <summary>Verifies PATCH maichart/{chartId}/publictags and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CommunityPatchOmitsUnspecifiedArrays()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            var changes = new TagChanges
            {
                Remove = new[] { "old" }
            };

            var result = await session.Client.Charts.PatchPublicTagsAsync(TestSession.ChartId, changes);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Patch, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/publictags");
            request.AssertJson("""{"remove":["old"]}""");
            Assert.Empty(result.Value!);
        }

        /// <summary>Verifies GET recommend/song and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RelatedSongsUseTheBackgroundClientAndEscapedHash()
        {
            using var session = new TestSession();
            session.Background.Enqueue(HttpStatusCode.OK, "[{\"id\":\"11111111-1111-4111-8111-111111111111\",\"title\":\"Match\"}]");

            var result = await session.Client.Recommendations.GetRelatedAsync(Samples.Hash, 50);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Background.Single(HttpMethod.Get,
                "/api3/api/recommend/song?hash=u%2F%2B9gjE3eW1Xv%2B7aHzaQ0w%3D%3D&limit=50");
            Assert.Empty(session.Api.Requests);
            Assert.Null(request.Body);
            Assert.Equal("Match", Assert.Single(result.Value!).Title);
        }
    }
}
