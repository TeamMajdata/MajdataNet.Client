using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks that invalid input cannot become a network request and omitted filters remain omitted.</summary>
    public sealed class RequestValidationTests
    {
        /// <summary>Checks missing arguments cannot accidentally target the current user or catalog.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task MissingRequestValuesAreRejectedLocally()
        {
            Assert.Throws<ArgumentNullException>(() => new MajdataNetClient(null!));
            using var session = new TestSession();
            var client = session.Client;
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Account.LoginAsync(null!));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Account.GetProfileAsync(" "));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Account.GetScoresAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Charts.ListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Charts.GetInfosAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Charts.GetInfosAsync([], null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Scores.SubmitAsync(new string('0', 64), null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Scores.SubmitLegacyAsync(TestSession.ChartId, null!));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Recommendations.ReportImpressionsAsync(null!));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Interactions.SetVoteAsync(TestSession.ChartId, -2));
            Assert.Throws<ArgumentNullException>(() => ScoresApi.IsLevelRouteUnsupported(null!));
            Assert.Throws<ArgumentException>(() => client.Files.GetAvatarUri("."));
            Assert.Empty(session.Api.Requests);
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Checks that default filter objects keep both unfiltered endpoint addresses unchanged.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DefaultFiltersDoNotAddPagingOrEmptyValues()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            await session.Client.Charts.ListAsync(new ChartListQuery());
            await session.Client.Account.GetScoresAsync(new ScoreQuery());
            Assert.Equal("/api3/api/maichart/list", session.Api.Requests[0].Uri.PathAndQuery);
            Assert.Equal("/api3/api/account/scores", session.Api.Requests[1].Uri.PathAndQuery);
        }

        /// <summary>Rejects invalid judgments on both score routes without sending a play.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task BothScoreFormatsRejectInvalidJudgments()
        {
            using var session = new TestSession();
            var api = session.Client.Scores;
            var levelHash = new string('a', 64);
            (JudgeDetail? Detail, JudgeStyle? Style)[] invalid =
            [
                (null, (JudgeStyle)(-1)),
                (null, (JudgeStyle)4),
                (new JudgeDetail { Tap = null! }, null),
                (new JudgeDetail { Hold = new JudgeInfo { LateGood = -1 } }, null),
                (new JudgeDetail { Slide = new JudgeInfo { FastGreat3rd = -1 } }, null),
                (new JudgeDetail { Break = new JudgeInfo { Perfect = -1 } }, null),
                (new JudgeDetail { Touch = new JudgeInfo { TooFast = -1 } }, null)
            ];
            foreach (var (detail, style) in invalid)
            {
                var current = new ScoreRequest { ChartId = TestSession.ChartId, Detail = detail, JudgeStyle = style };
                var legacy = new LegacyScoreRequest { Hash = "hash", Detail = detail, JudgeStyle = style };
                await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitAsync(levelHash, current));
                await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitLegacyAsync(TestSession.ChartId, legacy));
            }
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Rejects invalid numeric inputs before serialization.</summary>
        /// <param name="dx">The DX percentage.</param>
        /// <param name="classic">The classic percentage.</param>
        /// <param name="score">The DX score.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(-0.01, 100, 0)]
        [InlineData(101.01, 100, 0)]
        [InlineData(90, -1, 0)]
        [InlineData(90, 104.01, 0)]
        [InlineData(90, 100, -1)]
        [InlineData(90, double.PositiveInfinity, 10)]
        public async Task BothScoreFormatsRejectOutOfBoundsResults(double dx, double classic, long score)
        {
            using var session = new TestSession();
            var api = session.Client.Scores;
            var accuracy = new Accuracy { Dx = dx, Classic = classic };
            var current = new ScoreRequest { ChartId = TestSession.ChartId, Acc = accuracy, DxScore = score };
            var legacy = new LegacyScoreRequest { Hash = "hash", ChartLevel = 0, Acc = accuracy, DxScore = score };
            await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitAsync(new string('e', 64), current));
            await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitLegacyAsync(TestSession.ChartId, legacy));
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Checks the distinct routing identifiers required by newer and older clients.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task MissingOrMalformedScoreIdentitiesAreRejected()
        {
            using var session = new TestSession();
            var api = session.Client.Scores;
            var score = new ScoreRequest { ChartId = TestSession.ChartId };
            await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitAsync(null!, score));
            await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitAsync(new string('z', 64), score));
            await Assert.ThrowsAsync<ArgumentException>(() => api.SubmitLegacyAsync(TestSession.ChartId, new LegacyScoreRequest()));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                api.SubmitLegacyAsync(TestSession.ChartId, new LegacyScoreRequest { Hash = "h", ChartLevel = -1 }));
            Assert.Empty(session.Api.Requests);
        }
    }
}
