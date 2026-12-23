using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies the recommendation and impression background channel.</summary>
    public sealed class RecommendationsTests
    {
        /// <summary>Checks attribution and the end of a feed snapshot.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PlayFeedAndImpressionsShareSource()
        {
            using var session = new TestSession();
            session.Background.Enqueue(HttpStatusCode.OK, """
                [{"id":"11111111-1111-4111-8111-111111111111","hash":"h+/=","title":"one","levels":[null,"2"]}]
                """);
            session.Background.Enqueue(HttpStatusCode.OK, "[]");
            session.Background.Enqueue(HttpStatusCode.NoContent);
            var api = session.Client.Recommendations;
            var page = await api.GetFeedAsync(0, 100);
            var first = Assert.Single(page.Value!);
            Assert.Equal("one", first.Title);
            Assert.Null(first.Levels[0]);
            session.Background.Single(HttpMethod.Get, "/api3/api/recommend/feed?source=play-feed&page=0&pageSize=100");
            Assert.Empty((await api.GetFeedAsync(1, 100)).Value!);
            var report = await api.ReportImpressionsAsync([first.Hash]);
            Assert.Equal(HttpStatusCode.NoContent, report.StatusCode);
            Assert.True(report.IsSuccess);
            var request = session.Background.Requests[2];
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api3/api/recommend/impressions", request.Uri.PathAndQuery);
            using var body = JsonDocument.Parse(request.Body!);
            Assert.Equal("play-feed", body.RootElement.GetProperty("source").GetString());
            Assert.Equal("h+/=", body.RootElement.GetProperty("chartHashes")[0].GetString());
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Checks that source names and page limits follow the contract even with a shared sender.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OtherSourcesAndBoundaryValuesAreEncoded()
        {
            using var session = new TestSession();
            using var client = new MajdataNetClient(TestSession.ApiRoot, session.Http);
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            session.Api.Enqueue(HttpStatusCode.NoContent);
            await client.Recommendations.GetFeedAsync(RecommendationSource.Feed, 100, 1);
            session.Api.Single(HttpMethod.Get, "/api3/api/recommend/feed?source=feed&page=100&pageSize=1");
            await client.Recommendations.ReportImpressionsAsync(RecommendationSource.Related, Enumerable.Repeat("h", 100).ToArray());
            using var body = JsonDocument.Parse(session.Api.Requests[1].Body!);
            Assert.Equal("related", body.RootElement.GetProperty("source").GetString());
            Assert.Equal(100, body.RootElement.GetProperty("chartHashes").GetArrayLength());
        }

        /// <summary>Checks invalid paging, source and batch sizes are rejected before sending.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RejectsOutOfRangeRequests()
        {
            using var session = new TestSession();
            var api = session.Client.Recommendations;
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetFeedAsync(-1, 20));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetFeedAsync(101, 20));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetFeedAsync(0, 0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetFeedAsync(0, 101));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetFeedAsync(RecommendationSource.Related, 0, 30));
            await Assert.ThrowsAsync<ArgumentException>(() => api.ReportImpressionsAsync([]));
            await Assert.ThrowsAsync<ArgumentException>(() => api.ReportImpressionsAsync(new string[101]));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.ReportImpressionsAsync((RecommendationSource)99, ["h"]));
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Checks that cancelling foreground traffic leaves a background feed in flight.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task BackgroundSurvivesForegroundCancellation()
        {
            using var session = new TestSession();
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            session.Background.Respond = async (_, token) =>
            {
                started.SetResult();
                await finish.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("[]")
                };
            };
            var feed = session.Client.Recommendations.GetFeedAsync();
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            session.Http.CancelPendingRequests();
            finish.SetResult();
            Assert.True((await feed).IsSuccess);
        }
    }
}
