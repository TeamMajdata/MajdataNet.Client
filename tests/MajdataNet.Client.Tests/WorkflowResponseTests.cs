using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks alternate statuses, ambiguous outcomes and failed responses across endpoint groups.</summary>
    public sealed class WorkflowResponseTests
    {
        /// <summary>Distinguishes a remote session logout from the parameterless current-session operation.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SessionLogoutNamesOnlyTheSelectedSession()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"code":114514,"message":"ok"}""");
            var result = await session.Client.Account.LogoutAsync(Samples.Id);
            Assert.Equal(ApiReturnCode.Success, result.Value!.Code);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/account/logout?sessionId=0123456789abcdef01234567");
            Assert.Null(request.Body);
        }

        /// <summary>Retains optional activity and description fields and the default page size.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SessionAndCollectionMetadataRemainAvailable()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """[{"id":"sample","lastActiveTime":"2026-01-03T12:00:00Z"}]""");
            session.Api.Enqueue(HttpStatusCode.OK, """[{"id":"sample","description":"Favorite songs"}]""");
            var sessions = await session.Client.Account.GetSessionsAsync();
            var collections = await session.Client.Collections.ListAsync();
            Assert.Equal(3, Assert.Single(sessions.Value!).LastActiveTime.Day);
            Assert.Equal("Favorite songs", Assert.Single(collections.Value!).Description);
            Assert.Equal("/api3/api/collection/list?page=0&pageSize=30", session.Api.Requests[1].Uri.PathAndQuery);
        }

        /// <summary>Accepts the alternate cabinet permission response without retrying.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task AlreadyHandledGrantKeepsTheNoContentStatus()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NoContent);
            var result = await session.Client.Machine.PermitAuthorizationAsync("request");
            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Prevents an invalid challenge response from being treated as a usable key.</summary>
        /// <param name="body">The response payload.</param>
        /// <param name="type">The declared media type.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("", "text/plain")]
        [InlineData("  ", "text/plain")]
        [InlineData("null", "application/json")]
        [InlineData("{}", "application/json")]
        [InlineData("\"\"", "application/json")]
        public async Task MissingTextAndNonStringJsonAreFailures(string body, string type)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, body, type);
            var result = await session.Client.Account.RequestEmailChallengeAsync("user@example.invalid");
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.True(result.Error.OutcomeUnknown);
            Assert.Null(result.Value);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Compares failures on two read-only POST queries with an interrupted message submission.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReadOnlyPostsDoNotBecomeUncertainWrites()
        {
            using var session = new TestSession();
            session.Api.Respond = (_, _) => throw new HttpRequestException("simulated interruption");
            var query = new PeriodLeaderboardQuery
            {
                SongIds = [TestSession.ChartId],
                StartTime = Samples.Start,
                EndTime = Samples.Start.AddHours(1)
            };
            var period = await session.Client.Scores.GetPeriodLeaderboardAsync(query);
            var summaries = await session.Client.Interactions.GetSummariesAsync([TestSession.ChartId]);
            var sent = await session.Client.Messages.SendPrivateAsync(Samples.Id, "example");
            Assert.False(period.Error!.OutcomeUnknown);
            Assert.False(summaries.Error!.OutcomeUnknown);
            Assert.True(sent.Error!.OutcomeUnknown);
            Assert.Equal(ApiErrorKind.Transport, sent.Error.Kind);
            Assert.Equal(3, session.Api.Requests.Length);
        }

        /// <summary>Preserves a service conflict without resending a transfer offer.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ConflictingInvitationKeepsTheApplicationCode()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Conflict, """{"code":40002,"message":"No room"}""");
            var result = await session.Client.ChartTransfers.OfferAsync(TestSession.ChartId, Samples.Id, true, "sample");
            Assert.Equal(HttpStatusCode.Conflict, result.StatusCode);
            Assert.Equal(ApiReturnCode.TooManyElements, result.Error!.Code);
            Assert.False(result.Error.OutcomeUnknown);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Preserves a retry delay on invitation resend without scheduling another attempt.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvitationRateLimitIsReturnedToTheCaller()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMinutes(1));
            var result = await session.Client.Coauthors.ResendAsync(TestSession.ChartId, Samples.InvitationId, "owner");
            Assert.Equal(HttpStatusCode.TooManyRequests, result.StatusCode);
            Assert.Equal(TimeSpan.FromMinutes(1), result.RetryAfter!.Delta);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Preserves the older numeric missing-collection response.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PlainNumericCollectionErrorSurvives()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NotFound, "13", "text/plain");
            var result = await session.Client.Collections.GetHashesAsync(Samples.Id);
            Assert.Equal((ApiReturnCode)13, result.Error!.Code);
            Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        }

        /// <summary>Reports invalid timestamps as response failures while keeping the HTTP status.</summary>
        /// <param name="invalid">The invalid JSON timestamp token.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData("123")]
        [InlineData("\"not-a-time\"")]
        public async Task MalformedEventDatesAreRejected(string invalid)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"id\":\"demo\",\"createDate\":" + invalid + "}");
            var result = await session.Client.Events.GetAsync("demo");
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            Assert.Equal(ApiErrorKind.InvalidResponse, result.Error!.Kind);
            Assert.False(result.Error.OutcomeUnknown);
        }

        /// <summary>Keeps an authorization denial distinct from a malformed admin account.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ServerDenialDoesNotDeserializeASuccessPayload()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Forbidden, """{"code":60002,"message":"Permission denied"}""");
            var result = await session.Client.Admin.Users.GetAsync("demo");
            Assert.Equal(ApiReturnCode.PermissionDenied, result.Error!.Code);
            Assert.Null(result.Value);
        }
    }
}
