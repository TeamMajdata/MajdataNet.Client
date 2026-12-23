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
    /// <summary>Exercises chart listing, resource descriptors and UTC synchronization windows.</summary>
    public sealed class ChartsTests
    {
        /// <summary>Checks the optional page, escaped search parameters and additional metadata.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CatalogUsesUnpagedDefaultAndEscapedSearch()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"11111111-1111-4111-8111-111111111111","title":"谱面🎵","uploaderID":"a","designer":"tester",
                  "timestamp":"2026-11-27T16:32:59.123+08:00",
                  "levels":["1",null],"tags":["tag"],"publicTags":["public"],"coauthors":[{"id":"b","username":"co"}]}]
                """);
            Assert.Empty((await session.Client.Charts.ListAsync()).Value!);
            session.Api.Single(HttpMethod.Get, "/api3/api/maichart/list");
            var result = await session.Client.Charts.ListAsync(new ChartListQuery
            {
                Search = "hash:a+/=& b",
                Page = 0,
                Sort = "timep",
                IsRanking = true
            });
            Assert.Equal("/api3/api/maichart/list?sort=timep&search=hash%3Aa%2B%2F%3D%26%20b&page=0&isRanking=true",
                session.Api.Requests[1].Uri.PathAndQuery);
            var chart = Assert.Single(result.Value!);
            Assert.Equal("谱面🎵", chart.Title);
            Assert.Equal("a", chart.UploaderId);
            Assert.Equal(new DateTimeOffset(2026, 11, 27, 8, 32, 59, 123, TimeSpan.Zero), chart.Timestamp);
            Assert.Equal("co", Assert.Single(chart.Coauthors!).Username);
            Assert.Null(chart.Levels[1]);
            Assert.Equal("public", Assert.Single(chart.PublicTags));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => session.Client.Charts.ListAsync(new ChartListQuery { Page = -1 }));
        }

        /// <summary>Checks resource types, missing files and sparse level identities on the single chart endpoint.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ChartInfoUsesGuidAndKeepsSparseLevels()
        {
            using var session = new TestSession();
            var hash = new string('c', 64);
            session.Api.Enqueue(HttpStatusCode.OK, $$$"""
                {"metadata":{"id":"{{{TestSession.ChartId}}}","title":"title"},"resources":{
                  "maidata":{"url":"https://cdn.invalid/file","length":4000000000,"md5":"abc","sha256":"xyz"},
                  "track":{"length":4},"video":null,"coverArt":{"length":20},"thumbnail":{"length":2}},
                  "levelHashes":[null,"{{{hash}}}",null,null,null,null,null],"futureProperty":true}
                """);
            var result = await session.Client.Charts.GetInfoAsync(TestSession.ChartId);
            session.Api.Single(HttpMethod.Get, $"/api3/api/maichart/{TestSession.ChartId:D}/info");
            Assert.True(result.TryGetValue(out var info));
            Assert.Equal("title", info.Metadata.Title);
            Assert.Equal(7, info.LevelHashes.Length);
            Assert.Equal(hash, info.LevelHashes[1]);
            Assert.Null(info.LevelHashes[0]);
            var files = info.Resources!;
            Assert.Null(files.Video);
            Assert.Equal("https://cdn.invalid/file", files.Maidata!.Url!.AbsoluteUri);
            Assert.Equal(4000000000L, files.Maidata.Length);
            Assert.Equal("abc", files.Maidata.Md5);
            Assert.Equal("xyz", files.Maidata.Sha256);
            Assert.Equal(20, files.CoverArt!.Length);
            Assert.Equal(2, files.Thumbnail!.Length);
            Assert.Equal(4, files.Track!.Length);
        }

        /// <summary>Checks old responses without level hashes and mismatched single-chart identities.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LegacyInfoIsAcceptedButOtherChartsAreRejected()
        {
            using var session = new TestSession();
            const string Legacy = """{"metadata":{"id":"11111111-1111-4111-8111-111111111111"}}""";
            session.Api.Enqueue(HttpStatusCode.OK, Legacy);
            session.Api.Enqueue(HttpStatusCode.OK, Legacy);
            Assert.Empty((await session.Client.Charts.GetInfoAsync(TestSession.ChartId)).Value!.LevelHashes);
            var unexpected = await session.Client.Charts.GetInfoAsync(Guid.NewGuid());
            Assert.Equal(ApiErrorKind.InvalidResponse, unexpected.Error!.Kind);
        }

        /// <summary>Checks correct UTC formatting and distinguishes resource removal from an omitted change.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ChangesUseMillisecondUtcIntervalsAndThreeStateFiles()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"to":"2026-10-31T02:03:04.123Z","isComplete":true,"changes":[
                  {"chartId":"11111111-1111-4111-8111-111111111111","kind":1,"changedAt":"2026-10-31T02:03:04.121Z",
                  "resources":{"video":null,"track":{"length":123}},
                  "metadata":{"uploader":"other","publicTags":[]}}]}
                """);
            var from = new DateTimeOffset(2026, 10, 31, 10, 3, 3, 123, TimeSpan.FromHours(8)).AddTicks(4567);
            var result = await session.Client.Charts.GetChangesAsync(from, from.AddSeconds(1));
            const string Window = "/api3/api/maichart/changes?from=2026-10-31T02%3A03%3A03.123Z&to=2026-10-31T02%3A03%3A04.123Z";
            session.Api.Single(HttpMethod.Get, Window);
            Assert.True(result.Value!.IsComplete);
            Assert.Equal(123, result.Value.To.Millisecond);
            Assert.Equal(TimeSpan.Zero, result.Value.To.Offset);
            var change = Assert.Single(result.Value.Changes);
            Assert.Equal(ChartChangeKind.Modified, change.Kind);
            Assert.Equal(121, change.ChangedAt.Millisecond);
            Assert.Null(change.Resources!["video"]);
            Assert.False(change.Resources.ContainsKey("thumbnail"));
            Assert.Equal(123, change.Resources["track"]!.Length);
            Assert.Equal("other", change.Metadata!.Uploader);
            Assert.Null(change.Metadata.Tags);
            Assert.Empty(change.Metadata.PublicTags!);
        }

        /// <summary>Checks the initial incomplete range, absent upper bound and missing response boundary.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task IncompleteChangeSetIsNotAnError()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"isComplete":false,"to":"2026-10-31T00:00:00Z","changes":[]}""");
            session.Api.Enqueue(HttpStatusCode.OK, """{"isComplete":true,"changes":[]}""");
            var window = await session.Client.Charts.GetChangesAsync(DateTimeOffset.UnixEpoch);
            Assert.True(window.TryGetValue(out var result));
            Assert.False(result.IsComplete);
            Assert.Empty(result.Changes);
            session.Api.Single(HttpMethod.Get, "/api3/api/maichart/changes?from=1970-01-01T00%3A00%3A00.000Z");
            var invalid = await session.Client.Charts.GetChangesAsync(result.To);
            Assert.Equal(ApiErrorKind.InvalidResponse, invalid.Error!.Kind);
        }
    }
}
