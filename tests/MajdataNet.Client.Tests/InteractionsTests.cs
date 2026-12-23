using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks authenticated votes and chart comment semantics.</summary>
    public sealed class InteractionsTests
    {
        /// <summary>Checks the active user's vote and live comment count.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReadsPersonalSummary()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"chartId":"11111111-1111-4111-8111-111111111111","plays":123,"score":6,"upvotes":8,
                 "downvotes":2,"comments":7,"myVote":-1}
                """);
            var result = await session.Client.Interactions.GetSummaryAsync(TestSession.ChartId);
            Assert.Equal(123, result.Value!.Plays);
            Assert.Equal(7, result.Value.Comments);
            Assert.Equal(-1, result.Value.MyVote);
            session.Api.Single(HttpMethod.Get, $"/api3/api/maichart/{TestSession.ChartId:D}/interactsum");
        }

        /// <summary>Checks the requested vote is sent as the sole field of a PUT body.</summary>
        /// <param name="vote">The desired absolute vote.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(1)]
        public async Task SetsAbsoluteVote(int vote)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, $$"""{"score":1,"myVote":{{vote}},"upvotes":2,"downvotes":1}""");
            var result = await session.Client.Interactions.SetVoteAsync(TestSession.ChartId, vote);
            Assert.Equal(vote, result.Value!.MyVote);
            var request = session.Api.Single(HttpMethod.Put, $"/api3/api/maichart/{TestSession.ChartId:D}/vote");
            Assert.Equal($$"""{"value":{{vote}}}""", request.Body);
        }

        /// <summary>Checks the string-valued order and recursive replies.</summary>
        /// <param name="sort">The requested order.</param>
        /// <param name="wire">The corresponding service string.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(CommentSort.Best, "best")]
        [InlineData(CommentSort.Top, "top")]
        [InlineData(CommentSort.New, "new")]
        [InlineData(CommentSort.Old, "old")]
        [InlineData(CommentSort.Controversial, "controversial")]
        public async Task ReadsNestedComments(CommentSort sort, string wire)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, $$"""
                {"items":[{"id":"parent","author":"user","authorProfile":{"username":"user","nickname":"昵称"},
                "replies":[{"id":"reply","parentId":"parent","deleted":true,"authorProfile":null}]}],
                "total":1,"page":2,"pageSize":20,"sort":"{{wire}}"}
                """);
            var result = await session.Client.Interactions.GetCommentsAsync(TestSession.ChartId, sort, 2);
            Assert.Equal(sort, result.Value!.Sort);
            Assert.Null(result.Value.CommentCount);
            var parent = Assert.Single(result.Value.Items);
            Assert.Equal("昵称", parent.AuthorProfile!.Nickname);
            Assert.True(Assert.Single(parent.Replies).Deleted);
            session.Api.Single(HttpMethod.Get, $"/api3/api/maichart/{TestSession.ChartId:D}/comments?sort={wire}&page=2");
        }

        /// <summary>Checks creation metadata, text escaping and omission of a null parent.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PostsCommentsAndReplies()
        {
            using var session = new TestSession();
            var location = new Uri("/api/comment/new", UriKind.Relative);
            session.Api.Enqueue(HttpStatusCode.Created, """{"id":"new","body":"ok"}""").Headers.Location = location;
            session.Api.Enqueue(HttpStatusCode.Created, """{"id":"reply","parentId":"new"}""");
            const string Message = "line one\n\"谱面\" & <test>";
            var result = await session.Client.Interactions.PostCommentAsync(TestSession.ChartId, Message);
            Assert.Equal(location, result.Location);
            Assert.Empty(result.Value!.Replies);
            var request = session.Api.Single(HttpMethod.Post, $"/api3/api/maichart/{TestSession.ChartId:D}/comments");
            using var body = JsonDocument.Parse(request.Body!);
            Assert.Equal(Message, body.RootElement.GetProperty("body").GetString());
            Assert.False(body.RootElement.TryGetProperty("parentId", out _));
            var reply = await session.Client.Interactions.PostCommentAsync(TestSession.ChartId, "reply", "new");
            Assert.Equal("new", reply.Value!.ParentId);
            using var replyBody = JsonDocument.Parse(session.Api.Requests[1].Body!);
            Assert.Equal("new", replyBody.RootElement.GetProperty("parentId").GetString());
        }

        /// <summary>Checks that a rate limit never replays a comment and exposes the server delay.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RateLimitPreservesDelayWithoutReposting()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.TooManyRequests, """{"code":42900}""");
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(60));
            var result = await session.Client.Interactions.PostCommentAsync(TestSession.ChartId, "text");
            Assert.Equal(ApiReturnCode.TooManyRequests, result.Error!.Code);
            Assert.Equal(TimeSpan.FromSeconds(60), result.RetryAfter!.Delta);
            Assert.False(result.Error.OutcomeUnknown);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Checks input validation for votes and comment paging.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RejectsInvalidInteractionArguments()
        {
            using var session = new TestSession();
            var api = session.Client.Interactions;
            var id = TestSession.ChartId;
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.SetVoteAsync(id, 2));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetCommentsAsync(id, page: 0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetCommentsAsync(id, page: 10001));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetCommentsAsync(id, (CommentSort)99));
            await Assert.ThrowsAsync<ArgumentException>(() => api.PostCommentAsync(id, " "));
            Assert.Empty(session.Api.Requests);
        }
    }
}
