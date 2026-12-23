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
    /// <summary>Exercises the owner and recipient roles of chart ownership transfer.</summary>
    public sealed class ChartTransferTests
    {
        /// <summary>Verifies GET maichart/{chartId}/transfer and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OwnerSeesPendingTransferAndToken()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"pending":{"eventId":"22222222-2222-4222-8222-222222222222","recipientId":"0123456789abcdef01234567",
                "user":{"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue","avatarId":"default"},
                "keepOriginalOwnerAsCoauthor":true},"csrfToken":"owner"}
                """);

            var result = await session.Client.ChartTransfers.GetAsync(TestSession.ChartId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer");
            Assert.Null(request.Body);
            Assert.Equal("owner", result.Value!.CsrfToken);
            Assert.Equal(Samples.InvitationId, result.Value.Pending!.EventId);
            Assert.True(result.Value.Pending.KeepOriginalOwnerAsCoauthor);
            Assert.Equal("demo", result.Value.Pending.User!.Username);
        }

        /// <summary>Verifies POST maichart/{chartId}/transfer and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task TransferOfferAlwaysSendsTheExplicitCreditChoice()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Created, "{\"eventId\":\"22222222-2222-4222-8222-222222222222\"}");

            var result = await session.Client.ChartTransfers.OfferAsync(TestSession.ChartId, Samples.Id, false, "owner");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer");
            Assert.Equal("owner", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            request.AssertJson("""{"userId":"0123456789abcdef01234567","keepOriginalOwnerAsCoauthor":false}""");
            Assert.Equal(Samples.InvitationId, result.Value!.EventId);
        }

        /// <summary>Verifies GET maichart/{chartId}/transfer/search and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task TransferSearchEncodesAUsernamePrefix()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue","avatarId":"default"}]
                """);

            var result = await session.Client.ChartTransfers.SearchAsync(TestSession.ChartId, "a+b");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer/search?q=a%2Bb");
            Assert.Null(request.Body);
            Assert.Equal(Samples.Id, Assert.Single(result.Value!).Id);
        }

        /// <summary>Verifies GET maichart/{chartId}/transfer/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task TransferPreviewDoesNotSendATicket()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"title":"Title","artist":"Artist","designer":"A","uploader":"demo","csrfToken":"recipient",
                "keepOriginalOwnerAsCoauthor":false}
                """);

            var result = await session.Client.ChartTransfers.GetPreviewAsync(TestSession.ChartId, Samples.InvitationId);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer/22222222-2222-4222-8222-222222222222");
            Assert.Null(request.Body);
            Assert.Null(request.VerificationToken);
            Assert.False(result.Value!.KeepOriginalOwnerAsCoauthor);
            Assert.Equal("recipient", result.Value.CsrfToken);
        }

        /// <summary>Verifies POST maichart/{chartId}/transfer/{eventId}/decision and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task TransferRejectionPostsTicketAndFalse()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NoContent);

            var result = await session.Client.ChartTransfers.DecideAsync(TestSession.ChartId, Samples.InvitationId,
                new InvitationDecision("test-ticket", false), "recipient");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer/22222222-2222-4222-8222-222222222222/decision");
            Assert.Equal("recipient", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            request.AssertJson("""{"ticket":"test-ticket","accept":false}""");
        }

        /// <summary>Verifies POST maichart/{chartId}/transfer/{eventId}/resend and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task TransferResendAcceptsQueuedStatus()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Accepted);

            var result = await session.Client.ChartTransfers.ResendAsync(TestSession.ChartId, Samples.InvitationId, "owner");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Accepted, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer/22222222-2222-4222-8222-222222222222/resend");
            Assert.Equal("owner", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            Assert.Null(request.Body);
        }

        /// <summary>Verifies DELETE maichart/{chartId}/transfer/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task TransferWithdrawalTargetsASingleEvent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NoContent);

            var result = await session.Client.ChartTransfers.WithdrawAsync(TestSession.ChartId, Samples.InvitationId, "owner");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete,
                "/api3/api/maichart/11111111-1111-4111-8111-111111111111/transfer/22222222-2222-4222-8222-222222222222");
            Assert.Equal("owner", request.VerificationToken);
            Assert.False(session.Http.DefaultRequestHeaders.Contains("RequestVerificationToken"));
            Assert.Null(request.Body);
        }
    }
}
