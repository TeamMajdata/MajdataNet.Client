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
    /// <summary>Checks full response fields that are easy to lose when evolving DTOs.</summary>
    public sealed class ResponseContractTests
    {
        /// <summary>Checks moderation metadata, nullable links, the public author and timestamps.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CommentMetadataAndAuthorArePreserved()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {
                  "items": [{
                    "id": "00112233445566778899aabb",
                    "chartId": "11111111-1111-4111-8111-111111111111",
                    "chartTitle": "Chart", "chartHash": "h+/=", "parentId": null,
                    "depth": 0, "authorId": "00112233445566778899aacc", "author": "player",
                    "authorProfile": { "id": "00112233445566778899aacc", "username": "player", "avatarId": "default" },
                    "body": "edited", "createdAt": "2026-11-02T01:02:03Z", "editedAt": "2026-11-02T01:03:04Z",
                    "deleted": false, "removed": false, "score": -2, "myVote": -1, "replyCount": 4, "replies": []
                  }],
                  "total": 1, "commentCount": 5, "page": 1, "pageSize": 20, "sort": "best"
                }
                """);
            var result = await session.Client.Interactions.GetCommentsAsync(TestSession.ChartId);
            Assert.Equal(5, result.Value!.CommentCount);
            var item = Assert.Single(result.Value.Items);
            Assert.Equal(TestSession.ChartId, item.ChartId);
            Assert.Equal("Chart", item.ChartTitle);
            Assert.Equal("h+/=", item.ChartHash);
            Assert.Equal(0, item.Depth);
            Assert.Equal(item.AuthorId, item.AuthorProfile!.Id);
            Assert.Equal("default", item.AuthorProfile.AvatarId);
            Assert.Equal(TimeSpan.FromSeconds(61), item.EditedAt - item.CreatedAt);
            Assert.False(item.Deleted || item.Removed);
            Assert.Equal(-2, item.Score);
            Assert.Equal(-1, item.MyVote);
            Assert.Equal(4, item.ReplyCount);
            session.Api.Single(HttpMethod.Get, $"/api3/api/maichart/{TestSession.ChartId:D}/comments?sort=best&page=1");
        }

        /// <summary>Checks account scores from older servers without a level hash retain millisecond precision.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OlderScoreTimeAndMissingLevelIdentity()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"timestamp":"2026-12-02T01:02:03.456Z","chartLevel":6,"comboState":4,"hash":"hash"}]
                """);
            var result = await session.Client.Account.GetScoresAsync();
            var entry = Assert.Single(result.Value!);
            Assert.Equal(456, entry.Timestamp.Millisecond);
            Assert.Equal(ComboState.APPlus, entry.ComboState);
            Assert.Equal(6, entry.ChartLevel);
            Assert.Null(entry.LevelHash);
            Assert.Equal(string.Empty, entry.Id);
            Assert.Empty(entry.Modifications);
        }

        /// <summary>Accepts explicit nulls and older responses that omit the User-Agent.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ScoresAndPlaysAllowNullOrMissingUserAgents()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """[{"userAgent":null},{}]""");
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"chartId":"11111111-1111-4111-8111-111111111111","userAgent":null},
                 {"chartId":"11111111-1111-4111-8111-111111111111"}]
                """);
            session.Api.Enqueue(HttpStatusCode.OK, """{"scores":[[{"userAgent":null},{}],[],[],[],[],[],[],[]]}""");

            var scores = await session.Client.Account.GetScoresAsync();
            var plays = await session.Client.Account.GetRecentAsync("demo");
            var board = await session.Client.Scores.GetLeaderboardAsync(TestSession.ChartId);

            var expected = new string?[] { null, null };
            Assert.Equal(expected, scores.Value!.Select(score => score.UserAgent));
            Assert.Equal(expected, plays.Value!.Select(play => play.UserAgent));
            Assert.Equal(expected, board.Value!.Scores[0].Select(entry => entry.UserAgent));
            Assert.All(scores.Value!, score => Assert.Empty(score.Modifications));
            Assert.All(plays.Value!, play => Assert.Equal(string.Empty, play.PlayRecordId));
            Assert.All(plays.Value!, play => Assert.False(play.HasRecord));
            Assert.All(board.Value!.Scores[0], entry => Assert.Empty(entry.Modifications));
        }

        /// <summary>Checks that an absent business code stays distinct from zero even for a successful status payload.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task StatusRetainsStringCodesAndMissingCodes()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"code":"114514"}""");
            session.Api.Enqueue(HttpStatusCode.OK, """{"message":"ok"}""");
            var form = new LoginRequest("name", "sample");
            var login = await session.Client.Account.LoginAsync(form);
            Assert.Equal(ApiReturnCode.Success, login.Value!.Code);
            var logout = await session.Client.Account.LogoutAsync();
            Assert.Null(logout.Value!.Code);
        }

        /// <summary>Checks numeric and quoted business codes on both status and collection responses.</summary>
        /// <param name="token">The raw JSON code token.</param>
        /// <param name="expected">The expected typed business code.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("114514", ApiReturnCode.Success)]
        [InlineData("\"114514\"", ApiReturnCode.Success)]
        [InlineData("\"-114514\"", ApiReturnCode.Error)]
        [InlineData("0", (ApiReturnCode)0)]
        [InlineData("13", (ApiReturnCode)13)]
        [InlineData("\"69012\"", (ApiReturnCode)69012)]
        [InlineData("-2147483648", (ApiReturnCode)int.MinValue)]
        [InlineData("\"2147483647\"", (ApiReturnCode)int.MaxValue)]
        public async Task SuccessfulResponsesPreserveBusinessCodes(string token, ApiReturnCode expected)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":" + token + "}");
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":" + token + ",\"collection\":{\"id\":\"list\",\"items\":[]}}");

            var status = await session.Client.Server.PingAsync();
            var update = await session.Client.Collections.UpdateAsync(Samples.Id, new CollectionUpdate());

            Assert.True(status.TryGetValue(out var body));
            Assert.True(update.TryGetValue(out var result));
            Assert.Equal(expected, body.Code);
            Assert.Equal(expected, result.Code);
        }

        /// <summary>Verifies consumer source generation and the numeric representation of both business code properties.</summary>
        /// <param name="code">The business code to serialize.</param>
        [Theory]
        [InlineData(ApiReturnCode.Success)]
        [InlineData(ApiReturnCode.Error)]
        [InlineData((ApiReturnCode)0)]
        [InlineData((ApiReturnCode)69012)]
        public void ConsumerContractsWriteNumericCodes(ApiReturnCode code)
        {
            var json = StatusJsonContext.Default;
            var status = JsonSerializer.SerializeToElement(new ApiStatus { Code = code }, json.ApiStatus);
            var update = JsonSerializer.SerializeToElement(new CollectionUpdateResult { Code = code }, json.CollectionUpdateResult);

            Assert.Equal((int)code, status.GetProperty("code").GetInt32());
            Assert.Equal((int)code, update.GetProperty("code").GetInt32());
            Assert.Equal(code, status.Deserialize(json.ApiStatus)!.Code);
            Assert.Equal(code, update.Deserialize(json.CollectionUpdateResult)!.Code);
        }

        /// <summary>Preserves explicit null only for the nullable status code.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task NullCodeRespectsEachResponseContract()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":null}");
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":null,\"collection\":{\"id\":\"list\",\"items\":[]}}");

            var status = await session.Client.Server.PingAsync();
            var update = await session.Client.Collections.UpdateAsync(Samples.Id, new CollectionUpdate());

            Assert.True(status.TryGetValue(out var body));
            Assert.Null(body.Code);
            Assert.Equal(ApiErrorKind.InvalidResponse, update.Error!.Kind);
            Assert.True(update.Error.OutcomeUnknown);
        }

        /// <summary>Rejects named, non-integral and out-of-range values without treating them as missing codes.</summary>
        /// <param name="token">The invalid JSON code token.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("\"Success\"")]
        [InlineData("\"\"")]
        [InlineData("true")]
        [InlineData("1.5")]
        [InlineData("2147483648")]
        [InlineData("\"-2147483649\"")]
        public async Task InvalidStatusCodeReturnsAProtocolFailure(string token)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":" + token + "}");

            var status = await session.Client.Server.PingAsync();

            Assert.Null(status.Value);
            Assert.Equal(ApiErrorKind.InvalidResponse, status.Error!.Kind);
            Assert.False(status.Error.OutcomeUnknown);
        }
    }
}
