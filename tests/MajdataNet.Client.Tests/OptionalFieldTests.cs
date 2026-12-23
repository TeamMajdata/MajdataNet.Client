using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies optional request values, filters and exact enum spellings.</summary>
    public sealed class OptionalFieldTests
    {
        /// <summary>Checks the published spellings and a single ended-event filter.</summary>
        /// <param name="type">The public event target type.</param>
        /// <param name="wireName">The corresponding API filter.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(EventType.OuterLink, "outerLink")]
        [InlineData(EventType.EventTag, "eventTag")]
        [InlineData(EventType.Space, "space")]
        [InlineData(EventType.Season, "season")]
        public async Task EveryEventTargetHasAStableFilterName(EventType type, string wireName)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            var query = new EventQuery
            {
                Type = type,
                Statuses = [EventStatus.Ended]
            };
            var result = await session.Client.Events.ListAsync(query);
            Assert.Empty(result.Value!);
            session.Api.Single(HttpMethod.Get, $"/api3/api/event?type={wireName}&status=ended");
        }

        /// <summary>Checks the remaining application filters and omission of all optional filters.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task AllApplicationStatesAndUnfilteredQueriesRemainDistinct()
        {
            using var session = new TestSession();
            for (var i = 0; i < 4; i++)
            {
                session.Api.Enqueue(HttpStatusCode.OK, "[]");
            }
            var client = session.Client;
            await client.Events.ListAsync();
            await client.EventApplications.ListAsync();
            await client.Admin.Applications.ListAsync([ApplicationStatus.Rejected, ApplicationStatus.Withdrawn]);
            await client.Messages.ListAsync();
            var requests = session.Api.Requests;
            Assert.Equal("/api3/api/event", requests[0].Uri.PathAndQuery);
            Assert.Equal("/api3/api/event/applications", requests[1].Uri.PathAndQuery);
            Assert.Equal("/api3/api/admin/event/applications?status=rejected&status=withdrawn", requests[2].Uri.PathAndQuery);
            Assert.Equal("/api3/api/messages?limit=20", requests[3].Uri.PathAndQuery);
        }

        /// <summary>Checks that both adding and withdrawing a prior vote use the matching legacy direction.</summary>
        /// <param name="type">The vote direction.</param>
        /// <param name="wireName">The form value.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(InteractionType.Like, "like")]
        [InlineData(InteractionType.Dislike, "dislike")]
        public async Task CompatibilityVotesHaveNoCommentFields(InteractionType type, string wireName)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            session.Api.Enqueue(HttpStatusCode.OK);
            var api = session.Client.Interactions;
            Assert.True((await api.PostLegacyAsync(TestSession.ChartId, type)).IsSuccess);
            Assert.True((await api.DeleteLegacyAsync(TestSession.ChartId, type)).IsSuccess);
            var requests = session.Api.Requests;
            Assert.Equal(HttpMethod.Post, requests[0].Method);
            Assert.Equal(HttpMethod.Delete, requests[1].Method);
            Assert.All(requests, request => Assert.Equal("type=" + wireName, request.Body));
        }

        /// <summary>Checks an explicit zero-valued enum and nonempty ordered replacement.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CollectionUpdateRetainsExplicitVisibilityAndItemOrder()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"code":114514,"collection":{"id":"sample","items":["22222222-2222-4222-8222-222222222222",
                "11111111-1111-4111-8111-111111111111"]}}
                """);
            var update = new CollectionUpdate
            {
                Visibility = CollectionVisibility.Private,
                Items = [Samples.InvitationId, TestSession.ChartId]
            };
            var result = await session.Client.Collections.UpdateAsync(Samples.Id, update);
            Assert.Equal(update.Items, result.Value!.Collection.Items);
            Assert.Single(session.Api.Requests).AssertJson("""
                {"visibility":0,"items":["22222222-2222-4222-8222-222222222222","11111111-1111-4111-8111-111111111111"]}
                """);
        }

        /// <summary>Checks that the service receives named sort options and the default total mode.</summary>
        /// <param name="sort">The requested score metric.</param>
        /// <param name="wireName">The exact API metric name.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(PeriodSort.DxScore, "DXScore")]
        [InlineData(PeriodSort.DxAccuracy, "Acc.DX")]
        public async Task PeriodRankingDefaultAndDxScoreAreStringModes(PeriodSort sort, string wireName)
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            var query = new PeriodLeaderboardQuery
            {
                SongIds = [TestSession.ChartId],
                StartTime = Samples.Start,
                EndTime = Samples.Start.AddMinutes(1),
                SortBy = sort
            };
            var ranking = await session.Client.Scores.GetPeriodLeaderboardAsync(query);
            Assert.Empty(ranking.Value!);
            using var body = JsonDocument.Parse(Assert.Single(session.Api.Requests).Body!);
            Assert.Equal(wireName, body.RootElement.GetProperty("sortBy").GetString());
            Assert.Equal("total", body.RootElement.GetProperty("scoreType").GetString());
        }

        /// <summary>Distinguishes optional request bodies from omitted JSON properties.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PermanentBanOmitsTheBodyAndTimedBanCanOmitTheReason()
        {
            using var session = new TestSession();
            const string Account = """{"id":"a","username":"demo","state":"banned","groups":[]}""";
            session.Api.Enqueue(HttpStatusCode.OK, Account);
            session.Api.Enqueue(HttpStatusCode.OK, Account);
            var api = session.Client.Admin.Users;
            Assert.True((await api.BanAsync("demo")).IsSuccess);
            Assert.True((await api.BanAsync("demo", expiresAt: Samples.Start)).IsSuccess);
            Assert.Null(session.Api.Requests[0].Body);
            session.Api.Requests[1].AssertJson("""{"expiresAt":"2026-12-22T16:00:00.123Z"}""");
        }

        /// <summary>Sends an explicit user ID only on the background channel when requested.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task FeedCanVerifyTheExpectedAccountWithoutSwitchingSessions()
        {
            using var session = new TestSession();
            session.Background.Enqueue(HttpStatusCode.Forbidden, """{"code":60002}""");
            var result = await session.Client.Recommendations.GetFeedForUserAsync(Samples.Id, RecommendationSource.Feed);
            Assert.Equal(ApiReturnCode.PermissionDenied, result.Error!.Code);
            session.Background.Single(HttpMethod.Get,
                "/api3/api/recommend/feed?userId=0123456789abcdef01234567&source=feed&page=0&pageSize=30");
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Verifies that an omitted nickname does not become an empty form field.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ProfileCanChangeOnlyItsIntroduction()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"username":"demo","introduction":"new"}""");
            var update = new ProfileUpdate { Introduction = "new" };
            var result = await session.Client.Account.UpdateProfileAsync(update);
            Assert.Equal("new", result.Value!.Introduction);
            Assert.DoesNotContain("nickname", Assert.Single(session.Api.Requests).Body);
        }

        /// <summary>A suspension reason alone must omit the expiration field.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SuspensionCanIncludeAReasonWithoutAnEnd()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"x","username":"demo","groups":[],"state":"banned"}""");
            var result = await session.Client.Admin.Users.BanAsync("demo", "reason");
            Assert.True(result.IsSuccess);
            Assert.Single(session.Api.Requests).AssertJson("""{"reason":"reason"}""");
        }

        /// <summary>Parses untyped UTF-8 keys while rejecting malformed bytes as a response failure.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task MissingOrUnreadableTextHandlesContentTypeAndInvalidUtf8()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK).Content = new ByteArrayContent([65, 66]);
            session.Api.Enqueue(HttpStatusCode.OK).Content = new ByteArrayContent([0xff]);
            var valid = await session.Client.Account.RequestPasswordResetAsync("demo@example.invalid");
            var invalid = await session.Client.Account.RequestPasswordResetAsync("demo@example.invalid");
            Assert.Equal("AB", valid.Value);
            Assert.Equal(ApiErrorKind.InvalidResponse, invalid.Error!.Kind);
        }

        /// <summary>Accepts dotted and underscored slugs with an alphanumeric first character.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PublicEventIdsSupportInteriorSeparators()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"id":"2_event.test-2"}""");
            var result = await session.Client.Events.GetAsync("2_event.test-2");
            Assert.Equal("2_event.test-2", result.Value!.Id);
            session.Api.Single(HttpMethod.Get, "/api3/api/event/2_event.test-2");
        }
    }
}
