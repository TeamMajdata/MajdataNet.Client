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
    /// <summary>Validates disjoint score payloads, shared leaderboard fields and submission safety.</summary>
    public sealed class ScoresTests
    {
        /// <summary>The routing identity of a valid level.</summary>
        private static readonly string s_levelHash = new('a', 64);

        /// <summary>Builds a valid score for one chart.</summary>
        /// <returns>The request body without level routing data.</returns>
        private static ScoreRequest Score()
        {
            return new ScoreRequest
            {
                ChartId = TestSession.ChartId,
                Acc = new Accuracy
                {
                    Dx = 99.5,
                    Classic = 99.25
                },
                DxScore = 1200,
                ComboState = ComboState.FC
            };
        }

        /// <summary>Checks the 7 nullable hashes and 8 leaderboard partitions.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LeaderboardParsesNestedScores()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"hash":"h","levelHashes":[null,null,null,null,"level",null,null],
                 "scores":[[],[],[],[],[{"id":"123456789012345678901234",
                 "modifications":[{"play_record_id":"abcdefabcdefabcdefabcdef","type":31,"hasRecord":true}],
                 "acc":100.5,"comboState":3,"userAgent":"TestPlayer/2.1",
                 "timestamp":"2026-01-01T00:00:00Z",
                 "player":{"id":"f00000000000000000000000","username":"u","avatarId":"default","email":null}}],[],[],[]]}
                """);
            var board = (await session.Client.Scores.GetLeaderboardAsync(TestSession.ChartId)).Value!;
            session.Api.Single(HttpMethod.Get, $"/api3/api/maiscore/leaderboard/chart/by-id/{TestSession.ChartId:D}");
            Assert.Equal(7, board.LevelHashes.Length);
            Assert.Equal(8, board.Scores.Length);
            Assert.Empty(board.Scores[7]);
            var entry = Assert.Single(board.Scores[4]);
            Assert.Equal("default", entry.Player.AvatarId);
            Assert.Equal(ComboState.AP, entry.ComboState);
            Assert.Equal(100.5, entry.Acc);
            Assert.Equal("TestPlayer/2.1", entry.UserAgent);
            Assert.Equal("123456789012345678901234", entry.Id);
            var modification = Assert.Single(entry.Modifications);
            Assert.Equal("abcdefabcdefabcdefabcdef", modification.PlayRecordId);
            Assert.True(modification.HasRecord);
            Assert.Equal(ScoreModificationType.Initial | ScoreModificationType.DxAccuracy
                | ScoreModificationType.ClassicAccuracy | ScoreModificationType.DxScore
                | ScoreModificationType.ComboState, modification.Type);
        }

        /// <summary>Reads a best score with its modification log and without a play identifier.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ScoreDetailsAreReadById()
        {
            using var session = new TestSession();
            const string ScoreId = "123456789012345678901234";
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"123456789012345678901234",
                 "modifications":[{"play_record_id":"222222222222222222222222","type":31,"hasRecord":false},
                                  {"play_record_id":"abcdefabcdefabcdefabcdef","type":5,"hasRecord":true}],
                 "playerId":"111111111111111111111111","levelHash":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                 "chartId":"11111111-1111-4111-8111-111111111111","acc":{"dx":99.5,"classic":100.25},
                 "dxScore":1000,"comboState":1,"timestamp":"2026-12-25T00:00:00Z","userAgent":"TestPlayer/2.1"}
                """);

            var result = await session.Client.Scores.GetDetailsAsync(ScoreId);

            Assert.True(result.TryGetValue(out var details));
            Assert.Equal(ScoreId, details.Id);
            Assert.Equal("111111111111111111111111", details.PlayerId);
            Assert.Equal(TestSession.ChartId, details.ChartId);
            Assert.Equal(99.5, details.Acc.Dx);
            Assert.Equal(1000, details.DxScore);
            Assert.Equal(ComboState.FC, details.ComboState);
            Assert.Equal("TestPlayer/2.1", details.UserAgent);
            Assert.Null(details.HasRecord);
            Assert.Null(details.Detail);
            Assert.Null(details.JudgeStyle);
            Assert.NotNull(details.Modifications);
            Assert.Equal(2, details.Modifications.Length);
            Assert.False(details.Modifications[0].HasRecord);
            var modification = details.Modifications[1];
            Assert.True(modification.HasRecord);
            Assert.Equal("abcdefabcdefabcdefabcdef", modification.PlayRecordId);
            Assert.Equal(ScoreModificationType.DxAccuracy | ScoreModificationType.DxScore, modification.Type);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/by-id/" + ScoreId);
            Assert.Null(request.Body);
        }

        /// <summary>Rejects best-score changes that omit the source play identifier.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ScoreModificationRequiresTheSourcePlayId()
        {
            using var session = new TestSession();
            const string ScoreId = "123456789012345678901234";
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"123456789012345678901234","modifications":[{"type":1,"hasRecord":true}]}
                """);

            var result = await session.Client.Scores.GetDetailsAsync(ScoreId);

            Assert.False(result.IsSuccess);
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.Null(result.Value);
            session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/by-id/" + ScoreId);
        }

        /// <summary>Reads an individual play without a modification log.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task IndividualPlayDetailsUseTheSameLookupRoute()
        {
            using var session = new TestSession();
            const string PlayId = "ABCDEFABCDEFABCDEFABCDEF";
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"ABCDEFABCDEFABCDEFABCDEF","hasRecord":true,"dxScore":800}
                """);

            var result = await session.Client.Scores.GetDetailsAsync(PlayId);

            Assert.True(result.TryGetValue(out var details));
            Assert.Equal(PlayId, details.Id);
            Assert.True(details.HasRecord);
            Assert.Equal(800, details.DxScore);
            Assert.Null(details.Modifications);
            session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/by-id/" + PlayId);
        }

        /// <summary>Distinguishes an explicit false flag from an older server that omits replay availability.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReplayAvailabilityKeepsMissingAndFalseDistinct()
        {
            using var session = new TestSession();
            const string PlayId = "abcdefabcdefabcdefabcdef";
            const string BestId = "123456789012345678901234";
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"abcdefabcdefabcdefabcdef","hasRecord":false}""");
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"abcdefabcdefabcdefabcdef"}""");
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"123456789012345678901234","modifications":[{"play_record_id":"abcdefabcdefabcdefabcdef","type":1}]}
                """);

            var current = await session.Client.Scores.GetDetailsAsync(PlayId);
            var older = await session.Client.Scores.GetDetailsAsync(PlayId);
            var best = await session.Client.Scores.GetDetailsAsync(BestId);

            Assert.False(current.Value!.HasRecord);
            Assert.Equal(PlayId, older.Value!.Id);
            Assert.Null(older.Value.HasRecord);
            Assert.Null(older.Value.Detail);
            Assert.Null(older.Value.JudgeStyle);
            Assert.Null(best.Value!.HasRecord);
            Assert.False(Assert.Single(best.Value.Modifications!).HasRecord);
        }

        /// <summary>Returns a missing score as a business failure without a retry.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task MissingScoreDetailsReturnTheServiceFailure()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NotFound, """{"code":40400,"message":"No such score"}""");

            var result = await session.Client.Scores.GetDetailsAsync(new string('0', 24));

            Assert.False(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
            Assert.Equal(ApiReturnCode.NoSuchItem, result.Error!.Code);
            Assert.False(result.Error.OutcomeUnknown);
        }

        /// <summary>Checks that only the four public fields of the primary protocol are sent without a recording.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmitUsesTheLevelRouteAndAnExactJsonBody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"123456789012345678901234","play_record_id":"abcdefabcdefabcdefabcdef"}""");
            var result = await session.Client.Scores.SubmitAsync(s_levelHash, Score());
            Assert.True(result.IsSuccess);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maiscore/level/" + s_levelHash);
            Assert.Equal("TestHost/1.0", request.UserAgent);
            Assert.Equal("application/json", request.MediaType);
            using var document = JsonDocument.Parse(request.Body!);
            var root = document.RootElement;
            Assert.Equal(new[] { "acc", "chartId", "comboState", "dxScore" }, Names(root));
            Assert.Equal(TestSession.ChartId, root.GetProperty("chartId").GetGuid());
            Assert.Equal(1200, root.GetProperty("dxScore").GetInt64());
            Assert.Equal(1, root.GetProperty("comboState").GetInt32());
            Assert.Equal(99.5, root.GetProperty("acc").GetProperty("dx").GetDouble());
            Assert.Equal(99.25, root.GetProperty("acc").GetProperty("classic").GetDouble());
        }

        /// <summary>Checks the result-returning method reads both identifiers from a single submission.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmitWithResultReturnsServerIdentifiers()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"123456789012345678901234","play_record_id":"abcdefabcdefabcdefabcdef"}
                """);

            var result = await session.Client.Scores.SubmitWithResultAsync(s_levelHash, Score());

            Assert.True(result.TryGetValue(out var identifiers));
            Assert.Equal("123456789012345678901234", identifiers.Id);
            Assert.Equal("abcdefabcdefabcdefabcdef", identifiers.PlayRecordId);
            session.Api.Single(HttpMethod.Post, "/api3/api/maiscore/level/" + s_levelHash);
        }

        /// <summary>Treats missing identifiers in a successful submission response as an unknown write outcome.</summary>
        /// <param name="body">A submission response missing at least one identifier.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("{}")]
        [InlineData("""{"id":"123456789012345678901234"}""")]
        [InlineData("""{"play_record_id":"abcdefabcdefabcdefabcdef"}""")]
        public async Task SubmitWithResultRejectsMissingIdentifiers(string body)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, body);

            var result = await session.Client.Scores.SubmitWithResultAsync(s_levelHash, Score());

            Assert.False(result.IsSuccess);
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.True(result.Error.OutcomeUnknown);
        }

        /// <summary>Checks an explicit compatibility submission carries a chart hash and difficulty.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmitLegacyUsesTheChartRouteAndAnExactJsonBody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            var request = new LegacyScoreRequest
            {
                Hash = "a+/=",
                ChartLevel = 4,
                Acc = Score().Acc,
                DxScore = 1234,
                ComboState = ComboState.FCPlus
            };
            var result = await session.Client.Scores.SubmitLegacyAsync(TestSession.ChartId, request);
            Assert.True(result.IsSuccess);
            var posted = session.Api.Single(HttpMethod.Post, $"/api3/api/maichart/{TestSession.ChartId:D}/score");
            Assert.Equal("TestHost/1.0", posted.UserAgent);
            using var document = JsonDocument.Parse(posted.Body!);
            var root = document.RootElement;
            Assert.Equal(new[] { "acc", "chartLevel", "comboState", "dxScore", "hash" }, Names(root));
            Assert.Equal("a+/=", root.GetProperty("hash").GetString());
            Assert.Equal(4, root.GetProperty("chartLevel").GetInt32());
            Assert.Equal(2, root.GetProperty("comboState").GetInt32());
        }

        /// <summary>Checks the judgment keys and numeric styles on both score submission routes.</summary>
        /// <param name="style">The game setting selected by the caller.</param>
        /// <param name="value">The expected number in the JSON body.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(JudgeStyle.Default, 0)]
        [InlineData(JudgeStyle.Maji, 1)]
        [InlineData(JudgeStyle.Gachi, 2)]
        [InlineData(JudgeStyle.Gori, 3)]
        public async Task BothScoreFormatsSendJudgments(JudgeStyle style, int value)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"123456789012345678901234","play_record_id":"abcdefabcdefabcdefabcdef"}""");
            session.Api.Enqueue(HttpStatusCode.OK);
            var detail = new JudgeDetail
            {
                Tap = new JudgeInfo
                {
                    Miss = 1,
                    LateGood = 2,
                    LateGreat3rd = 3,
                    LateGreat2nd = 4,
                    LateGreat = 5,
                    LatePerfect3rd = 6,
                    LatePerfect2nd = 7,
                    Perfect = 8,
                    FastPerfect2nd = 9,
                    FastPerfect3rd = 10,
                    FastGreat = 11,
                    FastGreat2nd = 12,
                    FastGreat3rd = 13,
                    FastGood = 14,
                    TooFast = 15
                },
                Hold = new JudgeInfo { Perfect = 16 },
                Slide = new JudgeInfo { Perfect = 17 },
                Break = new JudgeInfo { Perfect = 18 },
                Touch = new JudgeInfo { Perfect = int.MaxValue }
            };
            var score = new ScoreRequest { ChartId = TestSession.ChartId, Detail = detail, JudgeStyle = style };
            var legacy = new LegacyScoreRequest { Hash = "hash", ChartLevel = 4, Detail = detail, JudgeStyle = style };

            Assert.True((await session.Client.Scores.SubmitWithResultAsync(s_levelHash, score)).IsSuccess);
            Assert.True((await session.Client.Scores.SubmitLegacyAsync(TestSession.ChartId, legacy)).IsSuccess);

            var requests = session.Api.Requests;
            Assert.Equal(2, requests.Length);
            Assert.All(requests, request => Assert.Equal(HttpMethod.Post, request.Method));
            Assert.Equal("/api3/api/maiscore/level/" + s_levelHash, requests[0].Uri.PathAndQuery);
            Assert.Equal($"/api3/api/maichart/{TestSession.ChartId:D}/score", requests[1].Uri.PathAndQuery);
            var fields = $$"""
                "acc":{"dx":0,"classic":0},"dxScore":0,"comboState":0,"judge_style":{{value}},
                "detail":{
                    "tap":{"miss":1,"lateGood":2,"lateGreat3rd":3,"lateGreat2nd":4,"lateGreat":5,
                           "latePerfect3rd":6,"latePerfect2nd":7,"perfect":8,"fastPerfect2nd":9,"fastPerfect3rd":10,
                           "fastGreat":11,"fastGreat2nd":12,"fastGreat3rd":13,"fastGood":14,"tooFast":15},
                    "hold":{{PerfectOnly(16)}}, "slide":{{PerfectOnly(17)}},
                    "break":{{PerfectOnly(18)}}, "touch":{{PerfectOnly(int.MaxValue)}}
                }
                """;
            requests[0].AssertJson($$"""{"chartId":"{{TestSession.ChartId:D}}",{{fields}}}""");
            requests[1].AssertJson($$"""{"hash":"hash","chartLevel":4,{{fields}}}""");
        }

        /// <summary>Builds the expected counts when every note of one type is a critical perfect.</summary>
        /// <param name="count">The number of notes of this type.</param>
        /// <returns>The JSON object with all fifteen grades.</returns>
        private static string PerfectOnly(int count)
        {
            return $$"""
                {"miss":0,"lateGood":0,"lateGreat3rd":0,"lateGreat2nd":0,"lateGreat":0,
                 "latePerfect3rd":0,"latePerfect2nd":0,"perfect":{{count}},"fastPerfect2nd":0,"fastPerfect3rd":0,
                 "fastGreat":0,"fastGreat2nd":0,"fastGreat3rd":0,"fastGood":0,"tooFast":0}
                """;
        }

        /// <summary>Checks that either judgment field can be sent without the other.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmittingOneJudgmentFieldOmitsTheOther()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            session.Api.Enqueue(HttpStatusCode.OK);
            var score = Score();
            score.JudgeStyle = JudgeStyle.Default;
            Assert.True((await session.Client.Scores.SubmitAsync(s_levelHash, score)).IsSuccess);
            score.JudgeStyle = null;
            score.Detail = new JudgeDetail();
            score.Detail.Break.FastGreat2nd = 3;
            Assert.True((await session.Client.Scores.SubmitAsync(s_levelHash, score)).IsSuccess);

            var requests = session.Api.Requests;
            using var style = JsonDocument.Parse(requests[0].Body!);
            Assert.Equal(0, style.RootElement.GetProperty("judge_style").GetInt32());
            Assert.False(style.RootElement.TryGetProperty("detail", out _));
            using var counts = JsonDocument.Parse(requests[1].Body!);
            Assert.False(counts.RootElement.TryGetProperty("judge_style", out _));
            var detail = counts.RootElement.GetProperty("detail");
            Assert.Equal(3, detail.GetProperty("break").GetProperty("fastGreat2nd").GetInt32());
            Assert.Equal(0, detail.GetProperty("tap").GetProperty("fastGreat2nd").GetInt32());
        }

        /// <summary>Reads individual grade counts and distinguishes the default style from an absent style.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PlayDetailsReadJudgmentsAndExplicitDefaultStyle()
        {
            using var session = new TestSession();
            const string PlayId = "abcdefabcdefabcdefabcdef";
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"abcdefabcdefabcdefabcdef","hasRecord":false,"judge_style":0,
                 "detail":{"tap":{"miss":1},"hold":{"latePerfect2nd":2},"slide":{"fastGreat3rd":3},
                           "break":{"perfect":4},"touch":{"tooFast":5}}}
                """);

            var result = await session.Client.Scores.GetDetailsAsync(PlayId);

            Assert.True(result.TryGetValue(out var play));
            Assert.Equal(JudgeStyle.Default, play.JudgeStyle);
            Assert.NotNull(play.Detail);
            Assert.Equal(1, play.Detail.Tap.Miss);
            Assert.Equal(2, play.Detail.Hold.LatePerfect2nd);
            Assert.Equal(3, play.Detail.Slide.FastGreat3rd);
            Assert.Equal(4, play.Detail.Break.Perfect);
            Assert.Equal(5, play.Detail.Touch.TooFast);
            Assert.Equal(0, play.Detail.Touch.Miss);
            session.Api.Single(HttpMethod.Get, "/api3/api/maiscore/by-id/" + PlayId);
        }

        /// <summary>Checks IO events preserve their order and wire fields while an explicit empty array stays present.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmitSerializesIoRecordsInPlayOrder()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            session.Api.Enqueue(HttpStatusCode.OK);
            var score = Score();
            score.Records =
            [
                new GameIORecord { Version = 1, InputId = 128, State = 1, TimestampMs = 1000 },
                new GameIORecord { Version = 127, InputId = 255, State = 0, TimestampMs = int.MinValue }
            ];

            Assert.True((await session.Client.Scores.SubmitAsync(s_levelHash, score)).IsSuccess);
            score.Records = [];
            Assert.True((await session.Client.Scores.SubmitAsync(s_levelHash, score)).IsSuccess);

            var requests = session.Api.Requests;
            Assert.All(requests, request => Assert.Equal(HttpMethod.Post, request.Method));
            using var recorded = JsonDocument.Parse(requests[0].Body!);
            var records = recorded.RootElement.GetProperty("records");
            Assert.Equal(2, records.GetArrayLength());
            Assert.Equal(1, records[0].GetProperty("version").GetInt32());
            Assert.Equal(128, records[0].GetProperty("inputId").GetInt32());
            Assert.Equal(1, records[0].GetProperty("state").GetInt32());
            Assert.Equal(1000, records[0].GetProperty("timestampMs").GetInt32());
            Assert.Equal(127, records[1].GetProperty("version").GetInt32());
            Assert.Equal(255, records[1].GetProperty("inputId").GetInt32());
            Assert.Equal(0, records[1].GetProperty("state").GetInt32());
            Assert.Equal(int.MinValue, records[1].GetProperty("timestampMs").GetInt32());
            using var empty = JsonDocument.Parse(requests[1].Body!);
            Assert.Equal(0, empty.RootElement.GetProperty("records").GetArrayLength());
            Assert.Equal(174762, GameIORecord.MaxRecordsPerPlay);
        }

        /// <summary>Checks the compatibility submission accepts the same optional IO records.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmitLegacySerializesIoRecords()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            var request = new LegacyScoreRequest
            {
                Hash = "hash",
                ChartLevel = 4,
                Records = [new GameIORecord { Version = 3, InputId = 12, State = 1, TimestampMs = int.MaxValue }]
            };

            Assert.True((await session.Client.Scores.SubmitLegacyAsync(TestSession.ChartId, request)).IsSuccess);

            var posted = session.Api.Single(HttpMethod.Post, $"/api3/api/maichart/{TestSession.ChartId:D}/score");
            using var document = JsonDocument.Parse(posted.Body!);
            var record = Assert.Single(document.RootElement.GetProperty("records").EnumerateArray());
            Assert.Equal(3, record.GetProperty("version").GetInt32());
            Assert.Equal(12, record.GetProperty("inputId").GetInt32());
            Assert.Equal(1, record.GetProperty("state").GetInt32());
            Assert.Equal(int.MaxValue, record.GetProperty("timestampMs").GetInt32());
        }

        /// <summary>Returns a sorted set of wire property names.</summary>
        /// <param name="root">The captured JSON object.</param>
        /// <returns>All property names in ordinal order.</returns>
        private static string[] Names(JsonElement root)
        {
            return root.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray();
        }

        /// <summary>Checks route support is only a hint and never causes an implicit second play.</summary>
        /// <param name="status">The response status.</param>
        /// <param name="body">The optional error body.</param>
        /// <param name="unsupported">Whether this is a legacy-routing hint.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(405, null, true)]
        [InlineData(501, null, true)]
        [InlineData(404, null, true)]
        [InlineData(404, "{\"code\":40499}", true)]
        [InlineData(404, "{\"code\":\"40499\"}", true)]
        [InlineData(404, "{\"code\":40400}", false)]
        [InlineData(404, "{\"code\":0}", false)]
        [InlineData(404, "{\"code\":13}", false)]
        [InlineData(404, "{\"code\":49999}", false)]
        [InlineData(400, "{\"code\":40000}", false)]
        [InlineData(403, null, false)]
        [InlineData(503, null, false)]
        public async Task FailedScoresAreNeverRetried(int status, string? body, bool unsupported)
        {
            using var session = new TestSession();
            session.Api.Enqueue((HttpStatusCode)status, body);
            var result = await session.Client.Scores.SubmitAsync(s_levelHash, Score());
            Assert.False(result.IsSuccess);
            Assert.Equal(unsupported, ScoresApi.IsLevelRouteUnsupported(result));
            Assert.Equal(status == 503, result.Error!.OutcomeUnknown);
            session.Api.Single(HttpMethod.Post, "/api3/api/maiscore/level/" + s_levelHash);
        }

        /// <summary>Models a completed server write followed by a lost response.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LostAcknowledgementLeavesOneUnconfirmedPlay()
        {
            using var session = new TestSession();
            var writes = 0;
            session.Api.Respond = (_, _) =>
            {
                writes++;
                throw new HttpRequestException("Response dropped after write.");
            };
            var result = await session.Client.Scores.SubmitAsync(s_levelHash, Score());
            Assert.Equal(1, writes);
            Assert.True(result.Error!.OutcomeUnknown);
            Assert.Equal(ApiErrorKind.Transport, result.Error.Kind);
            Assert.False(ScoresApi.IsLevelRouteUnsupported(result));
        }

        /// <summary>Checks local validation of routing identities and numeric limits.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidScoresDoNotSend()
        {
            using var session = new TestSession();
            var scores = session.Client.Scores;
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(new string('A', 64), Score()));
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync("short", Score()));
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitWithResultAsync(new string('A', 64), Score()));
            await Assert.ThrowsAsync<ArgumentException>(() => scores.GetDetailsAsync("invalid"));
            await Assert.ThrowsAsync<ArgumentException>(() => scores.GetDetailsAsync("0123456789abcdef0123456g"));
            var bad = Score();
            bad.Acc.Dx = double.NaN;
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(s_levelHash, bad));
            var invalidVersion = Score();
            invalidVersion.Records = [new GameIORecord { Version = 128 }];
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(s_levelHash, invalidVersion));
            var invalidState = Score();
            invalidState.Records = [new GameIORecord { State = 2 }];
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(s_levelHash, invalidState));
            var nullRecord = Score();
            nullRecord.Records = new GameIORecord[] { null! };
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(s_levelHash, nullRecord));
            var tooMany = Score();
            tooMany.Records = Enumerable.Repeat(new GameIORecord(), GameIORecord.MaxRecordsPerPlay + 1).ToArray();
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(s_levelHash, tooMany));
            var legacy = new LegacyScoreRequest { ChartLevel = 7, Hash = "h" };
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitLegacyAsync(TestSession.ChartId, legacy));
            Assert.Empty(session.Api.Requests);
        }
    }
}
