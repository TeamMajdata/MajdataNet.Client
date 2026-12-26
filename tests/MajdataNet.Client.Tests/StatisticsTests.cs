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
    /// <summary>Validates score and history query paths, aggregation and ranking metadata.</summary>
    public sealed class StatisticsTests
    {
        /// <summary>Verifies GET maiscore/leaderboard/chart/by-level/{levelHash} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LevelLeaderboardRetainsPlayerAndComboState()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"levelHash":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                "scores":[{"id":"123456789012345678901234",
                "modifications":[{"play_record_id":"abcdefabcdefabcdefabcdef","type":1,"hasRecord":true}],
                "player":{"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue",
                "avatarId":"default"},"comboState":4,"acc":101,"userAgent":"TestPlayer/2.1",
                "timestamp":"2026-12-22T16:00:00.123Z"}]}
                """);

            var result = await session.Client.Scores.GetLevelLeaderboardAsync(new string('a', 64));

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maiscore/leaderboard/chart/by-level/aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
            Assert.Null(request.Body);
            var item = Assert.Single(result.Value!.Scores);
            Assert.Equal(ComboState.APPlus, item.ComboState);
            Assert.Equal("TestPlayer/2.1", item.UserAgent);
            Assert.Equal("123456789012345678901234", item.Id);
            var modification = Assert.Single(item.Modifications);
            Assert.Equal("abcdefabcdefabcdefabcdef", modification.PlayRecordId);
            Assert.Equal(ScoreModificationType.DxAccuracy, modification.Type);
            Assert.True(modification.HasRecord);
            Assert.Equal("demo", item.Player.Username);
            Assert.Equal(new string('a', 64), result.Value.LevelHash);
        }

        /// <summary>Verifies POST maiscore/leaderboard/period and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PeriodRankingHonorsWireMetricNamesAndLongTotals()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"playerId":"0123456789abcdef01234567","username":"demo","totalDXScore":6000000000,"totalAccDX":223.25,
                "totalAccClassic":245.875,"player":null}]
                """);
            var query = new PeriodLeaderboardQuery
            {
                SongIds = new[] { TestSession.ChartId },
                StartTime = Samples.Start,
                EndTime = Samples.Start.AddDays(1),
                SortBy = PeriodSort.ClassicAccuracy,
                ScoreType = PeriodScoreType.Best
            };

            var result = await session.Client.Scores.GetPeriodLeaderboardAsync(query);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maiscore/leaderboard/period");
            request.AssertJson("""
                {"songIds":["11111111-1111-4111-8111-111111111111"],"startTime":"2026-12-23T00:00:00.1234567+08:00",
                "endTime":"2026-12-24T00:00:00.1234567+08:00","sortBy":"Acc.Classic","scoreType":"best"}
                """);
            var item = Assert.Single(result.Value!);
            Assert.Equal(6000000000L, item.TotalDxScore);
            Assert.Equal(223.25, item.TotalAccDx);
            Assert.Equal(245.875, item.TotalAccClassic);
            Assert.Null(item.Player);
        }

        /// <summary>Verifies GET maiscore/sum/chart/by-author/{username} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task AuthorTotalsIncludeCoauthoredCharts()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"geneTime":"2026-12-22T16:00:00.123Z","players":[{"userId":"0123456789abcdef01234567","username":"demo",
                "acc":{"dx":213.7,"classic":211.1},"player":{"id":"0123456789abcdef01234567","username":"demo",
                "nickname":"Blue","avatarId":"default"}}]}
                """);

            var result = await session.Client.Statistics.GetAuthorTotalsAsync("demo", 1, 7);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/sum/chart/by-author/demo?page=1&pageSize=7");
            Assert.Null(request.Body);
            Assert.Equal(213.7, Assert.Single(result.Value!.Players).Acc.Dx);
        }

        /// <summary>Verifies GET maiscore/rating/by-username/{username} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RatingDecodesDetailedScoresAndOrderedFeatures()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"featureOrder":["peak"],"feature":{"peak":123.75},"charts":["11111111-1111-4111-8111-111111111111"],
                "best":[{"id":"123456789012345678901234",
                "modifications":[{"play_record_id":"abcdefabcdefabcdefabcdef","type":2,"hasRecord":true}],
                "chartLevel":4,"userAgent":"TestPlayer/2.1","hash":"u/+9gjE3eW1Xv+7aHzaQ0w==",
                "levelHash":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","acc":{"dx":101,
                "classic":98.5},"chartInfo":{"id":"11111111-1111-4111-8111-111111111111","title":"Example"}}],"scoreCount":1,
                "chartCount":1}
                """);

            var result = await session.Client.Statistics.GetRatingAsync("demo");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/rating/by-username/demo");
            Assert.Null(request.Body);
            var rating = result.Value!;
            Assert.Equal(123.75, rating.Feature[Assert.Single(rating.FeatureOrder)]);
            var score = Assert.Single(rating.Best);
            Assert.Equal(101, score.Acc.Dx);
            Assert.Equal(4, score.ChartLevel);
            Assert.Equal("TestPlayer/2.1", score.UserAgent);
            Assert.Equal("123456789012345678901234", score.Id);
            var modification = Assert.Single(score.Modifications);
            Assert.Equal("abcdefabcdefabcdefabcdef", modification.PlayRecordId);
            Assert.Equal(ScoreModificationType.ClassicAccuracy, modification.Type);
            Assert.True(modification.HasRecord);
            Assert.Equal(Assert.Single(rating.Charts), score.ChartInfo!.Id);
        }

        /// <summary>Verifies GET maiscore/sum/all and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task AllScoresExposeSnapshotTime()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"geneTime":"2026-12-22T16:00:00.123Z","players":[{"userId":"0123456789abcdef01234567","username":"demo",
                "acc":{"dx":213.7,"classic":211.1},"player":{"id":"0123456789abcdef01234567","username":"demo",
                "nickname":"Blue","avatarId":"default"}}]}
                """);

            var result = await session.Client.Statistics.GetTotalsAsync(1, 7);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/sum/all?page=1&pageSize=7");
            Assert.Null(request.Body);
            Assert.Equal(123, result.Value!.GeneratedAt.Millisecond);
        }

        /// <summary>Verifies GET maiscore/sum/chart/by-hash/{hash} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ChartTotalsUseOneEncodedBase64Segment()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"geneTime":"2026-12-22T16:00:00.123Z","players":[{"userId":"0123456789abcdef01234567","username":"demo",
                "acc":{"dx":213.7,"classic":211.1},"player":null}]}
                """);

            var result = await session.Client.Statistics.GetChartTotalsByHashAsync(Samples.Hash, 1, 7);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maiscore/sum/chart/by-hash/u%2F%2B9gjE3eW1Xv%2B7aHzaQ0w%3D%3D?page=1&pageSize=7");
            Assert.Null(request.Body);
            Assert.Null(Assert.Single(result.Value!.Players).Player);
        }

        /// <summary>Verifies GET maiscore/sum/chart/by-id/{chartId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ChartTotalsAllowAnEmptyPage()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"geneTime\":\"2026-12-22T16:00:00.123Z\",\"players\":[]}");

            var result = await session.Client.Statistics.GetChartTotalsAsync(TestSession.ChartId, 1, 7);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maiscore/sum/chart/by-id/11111111-1111-4111-8111-111111111111?page=1&pageSize=7");
            Assert.Null(request.Body);
            Assert.Empty(result.Value!.Players);
        }

        /// <summary>Verifies GET maiscore/sum/chart/by-uploader/{uploader} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UploaderTotalsExposePublicProfiles()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"geneTime":"2026-12-22T16:00:00.123Z","players":[{"userId":"0123456789abcdef01234567","username":"demo",
                "acc":{"dx":213.7,"classic":211.1},"player":{"id":"0123456789abcdef01234567","username":"demo",
                "nickname":"Blue","avatarId":"default"}}]}
                """);

            var result = await session.Client.Statistics.GetUploaderTotalsAsync("demo", 1, 7);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/sum/chart/by-uploader/demo?page=1&pageSize=7");
            Assert.Null(request.Body);
            Assert.Equal("Blue", Assert.Single(result.Value!.Players).Player!.Nickname);
        }

        /// <summary>Verifies GET maiscore/sum/user/by-id/{userId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PlayerTotalByIdReadsBothAccuracySums()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"userId":"0123456789abcdef01234567","username":"demo","acc":{"dx":213.7,"classic":211.1},
                "player":{"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue","avatarId":"default"}}
                """);

            var result = await session.Client.Statistics.GetPlayerTotalAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/sum/user/by-id/0123456789abcdef01234567");
            Assert.Null(request.Body);
            Assert.Equal(213.7, result.Value!.Acc.Dx);
            Assert.Equal(211.1, result.Value.Acc.Classic);
        }

        /// <summary>Verifies GET maiscore/sum/user/by-username/{username} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PlayerTotalByNameRetainsTheUserIdentifier()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"userId":"0123456789abcdef01234567","username":"demo","acc":{"dx":213.7,"classic":211.1},
                "player":{"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue","avatarId":"default"}}
                """);

            var result = await session.Client.Statistics.GetPlayerTotalByUsernameAsync("demo");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/sum/user/by-username/demo");
            Assert.Null(request.Body);
            Assert.Equal(Samples.Id, result.Value!.UserId);
            Assert.Equal("demo", result.Value.Player!.Username);
        }

        /// <summary>Verifies GET maiscore/history/heatmap and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task HeatmapRetainsLifetimeTotalAndSparseDays()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"total\":5000000000,\"daily\":[{\"date\":\"2026-12-17\",\"count\":23}]}");

            var result = await session.Client.Statistics.GetHeatmapAsync(Samples.Id, 3650);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maiscore/history/heatmap?userId=0123456789abcdef01234567&days=3650");
            Assert.Null(request.Body);
            Assert.Equal(5000000000L, result.Value!.Total);
            var day = Assert.Single(result.Value.Daily);
            Assert.Equal("2026-12-17", day.Date);
            Assert.Equal(23, day.Count);
        }
    }
}
