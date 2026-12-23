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
    /// <summary>Checks the HTTP contract of invitations and accepted credits.</summary>
    public sealed class CoauthorTests
    {
        /// <summary>Verifies GET maichart/{chartId}/coauthors and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CreditsHandleUnavailableProfiles()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"isUploader":true,"maxCredits":10,"csrfToken":"owner",
                "entries":[{"eventId":"22222222-2222-4222-8222-222222222222","userId":"0123456789abcdef01234567",
                "status":"Pending","user":null}]}
                """);

            var result = await session.Client.Coauthors.ListAsync(TestSession.ChartId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors");
            Assert.Null(request.Body);
            Assert.True(result.Value!.IsUploader);
            Assert.Equal(10, result.Value.MaxCredits);
            var entry = Assert.Single(result.Value.Entries);
            Assert.Equal(CoauthorStatus.Pending, entry.Status);
            Assert.Null(entry.User);
        }

        /// <summary>Verifies POST maichart/{chartId}/coauthors and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ExistingCoauthorInviteReturnsTheOriginalEvent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"eventId\":\"22222222-2222-4222-8222-222222222222\"}");

            var result = await session.Client.Coauthors.InviteAsync(TestSession.ChartId, Samples.Id, "owner");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors");
            Assert.Equal("owner", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            request.AssertJson("""{"userId":"0123456789abcdef01234567"}""");
            Assert.Equal(Samples.InvitationId, result.Value!.EventId);
        }

        /// <summary>Verifies GET maichart/{chartId}/coauthors/search and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CoauthorSearchPreservesCase()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","username":"Demo","nickname":"Blue","avatarId":"default"}]
                """);

            var result = await session.Client.Coauthors.SearchAsync(TestSession.ChartId, "De");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors/search?q=De");
            Assert.Null(request.Body);
            Assert.Equal("Demo", Assert.Single(result.Value!).Username);
        }

        /// <summary>Verifies GET maichart/{chartId}/coauthors/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CoauthorPreviewReadsTheCaseSensitiveStatus()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"title":"Title","artist":"Artist","designer":"A","uploader":"demo","csrfToken":"recipient",
                "status":"Accepted"}
                """);

            var result = await session.Client.Coauthors.GetPreviewAsync(TestSession.ChartId, Samples.InvitationId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors/22222222-2222-4222-8222-222222222222");
            Assert.Null(request.Body);
            Assert.Equal(CoauthorStatus.Accepted, result.Value!.Status);
            Assert.Equal("recipient", result.Value.CsrfToken);
            Assert.Equal("demo", result.Value.Uploader);
        }

        /// <summary>Verifies POST maichart/{chartId}/coauthors/{eventId}/decision and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CoauthorApprovalUsesTheRecipientToken()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NoContent);

            var result = await session.Client.Coauthors.DecideAsync(TestSession.ChartId, Samples.InvitationId,
                new InvitationDecision("test-ticket", true), "recipient");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors/22222222-2222-4222-8222-222222222222/decision");
            Assert.Equal("recipient", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            request.AssertJson("""{"ticket":"test-ticket","accept":true}""");
        }

        /// <summary>Verifies POST maichart/{chartId}/coauthors/{eventId}/resend and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CoauthorResendQueuesTheInvitation()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Accepted);

            var result = await session.Client.Coauthors.ResendAsync(TestSession.ChartId, Samples.InvitationId, "owner");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Accepted, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors/22222222-2222-4222-8222-222222222222/resend");
            Assert.Equal("owner", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            Assert.Null(request.Body);
        }

        /// <summary>Verifies DELETE maichart/{chartId}/coauthors/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RemovingACreditIncludesTheExpectedState()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NoContent);

            var result = await session.Client.Coauthors.RemoveAsync(TestSession.ChartId, Samples.InvitationId,
                CoauthorStatus.Accepted, "owner");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/coauthors/22222222-2222-4222-8222-222222222222?status=Accepted");
            Assert.Equal("owner", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            Assert.Null(request.Body);
        }
    }
}
