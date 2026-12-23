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
            Assert.Equal(ApiCodes.Success, (await session.Client.Account.LoginAsync(form)).Value!.Code);
            Assert.Null((await session.Client.Account.LogoutAsync()).Value!.Code);
        }
    }
}
