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
                 "modifications":[{"playRecordId":"abcdefabcdefabcdefabcdef","type":31}],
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
            Assert.Equal(ScoreModificationType.Initial | ScoreModificationType.DxAccuracy
                | ScoreModificationType.ClassicAccuracy | ScoreModificationType.DxScore
                | ScoreModificationType.ComboState, modification.Type);
        }

        /// <summary>Checks that only the four public fields of the primary protocol are sent.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmitUsesTheLevelRouteAndAnExactJsonBody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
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
            var bad = Score();
            bad.Acc.Dx = double.NaN;
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitAsync(s_levelHash, bad));
            var legacy = new LegacyScoreRequest { ChartLevel = 7, Hash = "h" };
            await Assert.ThrowsAsync<ArgumentException>(() => scores.SubmitLegacyAsync(TestSession.ChartId, legacy));
            Assert.Empty(session.Api.Requests);
        }
    }
}
