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
    /// <summary>Checks compatibility forms, multi-chart summaries and individual comment operations.</summary>
    public sealed class DiscussionTests
    {
        /// <summary>Verifies GET maichart/{chartId}/interact and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LegacyTreeReadsMixedCaseDislikeFieldsAndReplies()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"isLiked":false,"isDisLiked":true,"disLikeCount":7,"plays":5,"likes":["demo"],
                "comments":[{"id":"0123456789abcdef01234567","content":"hello","sender":"demo",
                "timestamp":"2026-12-22T16:00:00.123Z","replies":[{"id":"bbbbbbbbbbbbbbbbbbbbbbbb","sender":"other",
                "content":"reply","replies":[]}]}]}
                """);

            var result = await session.Client.Interactions.GetLegacyAsync(TestSession.ChartId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/interact");
            Assert.Null(request.Body);
            Assert.True(result.Value!.IsDisliked);
            Assert.Equal(7, result.Value.DislikeCount);
            var item = Assert.Single(result.Value.Comments);
            Assert.Equal("reply", Assert.Single(item.Replies).Content);
        }

        /// <summary>Verifies POST maichart/{chartId}/interact and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LegacyReplyEncodesItsOptionalParent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);

            var result = await session.Client.Interactions.PostLegacyAsync(TestSession.ChartId, InteractionType.Comment,
                "a+b &", Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/interact");
            Assert.Equal("application/x-www-form-urlencoded", request.MediaType);
            Assert.Equal("type=comment&content=a%2Bb+%26&replyTo=0123456789abcdef01234567", request.Body);
        }

        /// <summary>Verifies DELETE maichart/{chartId}/interact and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LegacyDeleteKeepsTheHyphenatedFormField()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);

            var result = await session.Client.Interactions.DeleteLegacyAsync(TestSession.ChartId, InteractionType.Comment,
                Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/interact");
            Assert.Equal("application/x-www-form-urlencoded", request.MediaType);
            Assert.Equal("type=comment&comment-id=0123456789abcdef01234567", request.Body);
        }

        /// <summary>Verifies POST maichart/interactsum and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SummaryBatchSendsAnArrayAndAcceptsDeduplicatedResults()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"chartId":"11111111-1111-4111-8111-111111111111","plays":5,"myVote":-1,"score":2,"comments":9}]
                """);

            var result = await session.Client.Interactions.GetSummariesAsync(new[] { TestSession.ChartId, TestSession.ChartId });

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maichart/interactsum");
            request.AssertJson("""["11111111-1111-4111-8111-111111111111","11111111-1111-4111-8111-111111111111"]""");
            var summary = Assert.Single(result.Value!);
            Assert.Equal(5, summary.Plays);
            Assert.Equal(-1, summary.MyVote);
        }

        /// <summary>Verifies GET comment/{commentId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ThreadSelectsAReplyOrder()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"item":{"id":"0123456789abcdef01234567","body":"Text","chartId":"11111111-1111-4111-8111-111111111111",
                "author":"demo","replies":[{"id":"reply","body":"Hi"}],"chartTitle":"Chart"},"sort":"controversial"}
                """);

            var result = await session.Client.Comments.GetThreadAsync(Samples.Id, CommentSort.Controversial);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/comment/0123456789abcdef01234567?sort=controversial");
            Assert.Null(request.Body);
            Assert.Equal(CommentSort.Controversial, result.Value!.Sort);
            Assert.Equal("Chart", result.Value.Item.ChartTitle);
            Assert.Equal("Hi", Assert.Single(result.Value.Item.Replies).Body);
        }

        /// <summary>Verifies PATCH comment/{commentId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CommentEditSendsBodyWithoutParent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","body":"Text","chartId":"11111111-1111-4111-8111-111111111111",
                "author":"demo","replies":[],"editedAt":"2026-12-22T16:00:00.123Z"}
                """);

            var result = await session.Client.Comments.EditAsync(Samples.Id, "Text");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Patch, "/api3/api/comment/0123456789abcdef01234567");
            request.AssertJson("""{"body":"Text"}""");
            Assert.Equal("Text", result.Value!.Body);
            Assert.NotNull(result.Value.EditedAt);
        }

        /// <summary>Verifies DELETE comment/{commentId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CommentDeletionDecodesPlaceholderSemantics()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"ok\":true,\"purged\":false}");

            var result = await session.Client.Comments.DeleteAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/comment/0123456789abcdef01234567");
            Assert.Null(request.Body);
            Assert.True(result.Value!.Ok);
            Assert.False(result.Value.Purged);
        }

        /// <summary>Verifies PUT comment/{commentId}/vote and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CommentVoteRequiresOnlyScoreAndPersonalVote()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"myVote\":-1,\"score\":-3}");

            var result = await session.Client.Comments.SetVoteAsync(Samples.Id, -1);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/comment/0123456789abcdef01234567/vote");
            request.AssertJson("""{"value":-1}""");
            Assert.Equal(-3, result.Value!.Score);
            Assert.Equal(-1, result.Value.MyVote);
        }

        /// <summary>Verifies GET account/comments and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UserCommentListAllowsAMissingChart()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"items":[{"id":"0123456789abcdef01234567","chartId":null,"chartHash":"","body":"orphan"}],"total":45,
                "page":3,"pageSize":20}
                """);

            var result = await session.Client.Comments.ListByUserAsync("a+b", CommentSort.Top, 3);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/account/comments?username=a%2Bb&sort=top&page=3");
            Assert.Null(request.Body);
            Assert.Equal(45, result.Value!.Total);
            Assert.Null(Assert.Single(result.Value.Items).ChartId);
            Assert.Equal(3, result.Value.Page);
        }
    }
}
