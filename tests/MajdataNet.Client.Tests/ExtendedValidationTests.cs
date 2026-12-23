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
    /// <summary>Verifies that ambiguous or invalid arguments never reach the network.</summary>
    public sealed class ExtendedValidationTests
    {
        /// <summary>Checks page origins, upper bounds and sizes before issuing a request.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidPagingCannotSendRequests()
        {
            using var session = new TestSession();
            var client = session.Client;
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Collections.ListAsync(new CollectionQuery { Page = -1 }));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Statistics.GetTotalsAsync(0, 0));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Comments.ListByUserAsync("demo", page: 0));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Comments.ListByUserAsync("demo", page: 10001));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Comments.ListByUserAsync("demo", CommentSort.Best));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Comments.SetVoteAsync(Samples.Id, 2));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Comments.SetVoteAsync(Samples.Id, -2));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Messages.ListAsync(limit: 0));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Messages.ListAsync(limit: 101));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Statistics.GetHeatmapAsync(Samples.Id, 0));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Statistics.GetHeatmapAsync(Samples.Id, 3651));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Recommendations.GetRelatedAsync(Samples.Hash, 0));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Recommendations.GetRelatedAsync(Samples.Hash, 51));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Charts.GetRadarAsync(TestSession.ChartId, -1));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Charts.GetRadarAsync(TestSession.ChartId, 7));
            Assert.Empty(session.Api.Requests);
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Ensures missing account values, blank messages and invalid resource identifiers are rejected locally.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task NoRemoteRequestForInvalidAccountData()
        {
            using var session = new TestSession();
            var client = session.Client;
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Account.GetRecentAsync(" "));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Account.RequestEmailChallengeAsync(""));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Account.ConfirmPasswordResetAsync(null!));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Account.RegisterAsync(new RegistrationRequest()));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Account.UpdateProfileAsync(null!));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Account.AddFavoritesAsync(null!));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Collections.GetSongsAsync("."));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Collections.DeleteAsync(".."));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Comments.GetThreadAsync(""));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Messages.SendPrivateAsync(Samples.Id, "   "));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Messages.ListAsync("  "));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Messages.MarkReadAsync(".."));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Admin.Messages.NotifyAsync(" ", "hello"));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Admin.Groups.AddMemberAsync("demo", ".."));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Admin.Users.CreateAsync(new AdminCreateUser()));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Admin.Users.UpdateAsync("demo", null!));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Admin.Users.BanAsync("demo", new string('a', 501)));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Admin.Applications.RejectAsync(Samples.Id, new string('x', 501)));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Admin.Messages.BroadcastAsync(new string('a', 3999) + "🌐"));
            Assert.Empty(session.Api.Requests);
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Rejects blank or multiline verification tokens, impossible states and invalid searches.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidOffersAndDecisionsStayLocal()
        {
            using var session = new TestSession();
            var client = session.Client;
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.ChartTransfers.OfferAsync(TestSession.ChartId, " ", true, "owner"));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.ChartTransfers.SearchAsync(TestSession.ChartId, new string('a', 25)));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.ChartTransfers.DecideAsync(TestSession.ChartId, Samples.InvitationId, null!, "token"));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Coauthors.InviteAsync(TestSession.ChartId, Samples.Id, " "));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Coauthors.ResendAsync(TestSession.ChartId, Samples.InvitationId, "a\rb"));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.ChartTransfers.WithdrawAsync(TestSession.ChartId, Samples.InvitationId, "a\nb"));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Coauthors.RemoveAsync(TestSession.ChartId, Samples.InvitationId, (CoauthorStatus)42, "token"));
            Assert.Empty(session.Api.Requests);
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Rejects mismatched vote and comment data for both form methods.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidLegacyInteractionsCannotDiscardExtraFields()
        {
            using var session = new TestSession();
            var client = session.Client;
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Interactions.PostLegacyAsync(TestSession.ChartId, InteractionType.Comment));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Interactions.PostLegacyAsync(TestSession.ChartId, InteractionType.Like, "extra"));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Interactions.PostLegacyAsync(TestSession.ChartId, InteractionType.Dislike, replyTo: Samples.Id));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Interactions.DeleteLegacyAsync(TestSession.ChartId, InteractionType.Comment));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Interactions.DeleteLegacyAsync(TestSession.ChartId, InteractionType.Like, Samples.Id));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Interactions.DeleteLegacyAsync(TestSession.ChartId, (InteractionType)3));
            Assert.Empty(session.Api.Requests);
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Rejects reserved event paths, changed IDs, invalid dates and undefined event filters.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidEventInputsStayLocal()
        {
            using var session = new TestSession();
            var client = session.Client;
            var tooShort = Samples.Event();
            tooShort.EndDate = tooShort.CreateDate.AddTicks(1);
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.GetAsync("Applications"));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.GetAsync(new string('x', 65)));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.GetAsync("_invalid"));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.GetAsync("event/other"));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.CreateAsync(Samples.Event(null)));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.ReplaceAsync("another", Samples.Event()));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.CreateAsync(tooShort));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.ListAsync(new EventQuery { Type = (EventType)7 }));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Events.ListAsync(new EventQuery { Category = (EventCategory)0 }));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Events.ListAsync(new EventQuery { Category = (EventCategory)6 }));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.Events.ListAsync(new EventQuery { Statuses = [(EventStatus)7] }));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.EventApplications.ListAsync([(ApplicationStatus)7]));
            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => client.EventApplications.SubmitAsync((ApplicationKind)9, Samples.Event()));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Events.UploadImageAsync(null!));
            Assert.Empty(session.Api.Requests);
            Assert.Empty(session.Background.Requests);
        }

        /// <summary>Rejects empty or oversized recipient tickets before a decision can be created.</summary>
        [Fact]
        public void InvitationTicketRequiresBoundedText()
        {
            Assert.Throws<ArgumentException>(() => new InvitationDecision(" ", true));
            Assert.Throws<ArgumentOutOfRangeException>(() => new InvitationDecision(new string('x', 2049), false));
        }

        /// <summary>Requires a lowercase hash or a nonempty chart set with a valid time range and ranking modes.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InvalidScoreQueriesAreRejectedBeforeSending()
        {
            using var session = new TestSession();
            var api = session.Client.Scores;
            await Assert.ThrowsAsync<ArgumentException>(() => api.GetLevelLeaderboardAsync(new string('A', 64)));
            var query = new PeriodLeaderboardQuery
            {
                StartTime = Samples.Start,
                EndTime = Samples.Start.AddHours(1)
            };
            await Assert.ThrowsAsync<ArgumentException>(() => api.GetPeriodLeaderboardAsync(query));
            query.SongIds = null!;
            await Assert.ThrowsAsync<ArgumentException>(() => api.GetPeriodLeaderboardAsync(query));
            query.SongIds = [TestSession.ChartId];
            query.EndTime = query.StartTime;
            await Assert.ThrowsAsync<ArgumentException>(() => api.GetPeriodLeaderboardAsync(query));
            query.EndTime = Samples.Start.AddHours(1);
            query.SortBy = (PeriodSort)17;
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetPeriodLeaderboardAsync(query));
            query.SortBy = PeriodSort.DxScore;
            query.ScoreType = (PeriodScoreType)7;
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => api.GetPeriodLeaderboardAsync(query));
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Rejects dot segments and missing directory components.</summary>
        [Fact]
        public void ImageKeyCannotTraverseTheProxyPrefix()
        {
            using var session = new TestSession();
            Assert.Throws<ArgumentException>(() => session.Client.Files.GetEventImageUri("../picture.webp"));
            Assert.Throws<ArgumentException>(() => session.Client.Files.GetEventImageUri("EventImages//picture.webp"));
            Assert.Throws<ArgumentException>(() => session.Client.Files.GetEventImageUri("EventImages/./picture.webp"));
        }
    }
}
