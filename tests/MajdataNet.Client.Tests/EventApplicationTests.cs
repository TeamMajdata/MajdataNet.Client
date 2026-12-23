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
    /// <summary>Verifies the distinct organizer and administrator application contracts.</summary>
    public sealed class EventApplicationTests
    {
        /// <summary>Verifies GET event/applications and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OrganizerListUsesThePersonalApplicationRoute()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","kind":"create","status":"pending","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}]
                """);
            var states = new[] { ApplicationStatus.Pending, ApplicationStatus.Approved };

            var result = await session.Client.EventApplications.ListAsync(states);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/event/applications?status=pending&status=approved");
            Assert.Null(request.Body);
            Assert.Equal(ApplicationStatus.Pending, Assert.Single(result.Value!).Status);
        }

        /// <summary>Verifies GET event/applications/{applicationId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OrganizerLookupReadsTheProposedEvent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","kind":"create","status":"pending","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}
                """);

            var result = await session.Client.EventApplications.GetAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/event/applications/0123456789abcdef01234567");
            Assert.Null(request.Body);
            Assert.Equal("Winter-26", result.Value!.Event.Id);
            Assert.Equal("demo", result.Value.ApplicantUsername);
            Assert.Null(result.Value.ReviewerId);
        }

        /// <summary>Verifies POST event/applications and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SubmissionHasKindAndEventEnvelope()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.Created, """
                {"id":"0123456789abcdef01234567","kind":"update","status":"pending","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}
                """);
            response.Headers.Location = new Uri("/api/event/applications/0123456789abcdef01234567", UriKind.Relative);

            var result = await session.Client.EventApplications.SubmitAsync(ApplicationKind.Update, Samples.Event());

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            Assert.Equal("/api/event/applications/0123456789abcdef01234567", result.Location!.OriginalString);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/event/applications");
            request.AssertJson("""
                {"kind":"update","event":{"id":"Winter-26","type":"eventTag","asset":"winter",
                "imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp","alt":"Banner","title":"Winter","category":2,
                "createDate":"2026-12-22T16:00:00.123Z","endDate":"2026-12-23T16:00:00.123Z","description":""}}
                """);
            Assert.Equal(ApplicationKind.Update, result.Value!.Kind);
        }

        /// <summary>Verifies PUT event/applications/{applicationId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ProposalReplacementUsesUnwrappedDraftFields()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","kind":"create","status":"pending","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}
                """);

            var result = await session.Client.EventApplications.ReplaceAsync(Samples.Id, Samples.Event(null));

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/event/applications/0123456789abcdef01234567");
            request.AssertJson("""
                {"type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""}
                """);
            Assert.Equal(ApplicationKind.Create, result.Value!.Kind);
        }

        /// <summary>Verifies DELETE event/applications/{applicationId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task WithdrawalReturnsTheRetainedApplication()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","kind":"create","status":"withdrawn","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}
                """);

            var result = await session.Client.EventApplications.WithdrawAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/event/applications/0123456789abcdef01234567");
            Assert.Null(request.Body);
            Assert.Equal(ApplicationStatus.Withdrawn, result.Value!.Status);
        }

        /// <summary>Verifies GET admin/event/applications and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReviewListUsesTheAdministrationRoute()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","kind":"create","status":"pending","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}]
                """);
            var states = new[] { ApplicationStatus.Pending, ApplicationStatus.Approved };

            var result = await session.Client.Admin.Applications.ListAsync(states);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/admin/event/applications?status=pending&status=approved");
            Assert.Null(request.Body);
            Assert.Equal(Samples.Id, Assert.Single(result.Value!).ApplicantId);
        }

        /// <summary>Verifies GET admin/event/applications/{applicationId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReviewLookupIncludesReviewerInformation()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","kind":"create","status":"approved","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":"aaaaaaaaaaaaaaaaaaaaaaaa","reviewedAt":"2026-12-23T16:00:00.123Z","reviewNote":"Approved"}
                """);

            var result = await session.Client.Admin.Applications.GetAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/admin/event/applications/0123456789abcdef01234567");
            Assert.Null(request.Body);
            Assert.Equal(ApplicationStatus.Approved, result.Value!.Status);
            Assert.NotNull(result.Value.ReviewedAt);
            Assert.Equal("Approved", result.Value.ReviewNote);
        }

        /// <summary>Verifies POST admin/event/applications/{applicationId}/approve and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ApprovalCanOmitTheOptionalRequestBody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","kind":"create","status":"approved","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":null}
                """);

            var result = await session.Client.Admin.Applications.ApproveAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/admin/event/applications/0123456789abcdef01234567/approve");
            Assert.Null(request.Body);
            Assert.Equal(ApplicationStatus.Approved, result.Value!.Status);
        }

        /// <summary>Verifies POST admin/event/applications/{applicationId}/reject and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RejectionTrimsTheNoteBeforePosting()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","kind":"create","status":"rejected","event":{"id":"Winter-26",
                "type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""},"applicantId":"0123456789abcdef01234567",
                "applicantUsername":"demo","submittedAt":"2026-12-22T16:00:00.123Z","updatedAt":"2026-12-23T16:00:00.123Z",
                "reviewerId":null,"reviewedAt":null,"reviewNote":"revise"}
                """);

            var result = await session.Client.Admin.Applications.RejectAsync(Samples.Id, "  revise  ");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/admin/event/applications/0123456789abcdef01234567/reject");
            request.AssertJson("""{"note":"revise"}""");
            Assert.Equal(ApplicationStatus.Rejected, result.Value!.Status);
            Assert.Equal("revise", result.Value.ReviewNote);
        }
    }
}
