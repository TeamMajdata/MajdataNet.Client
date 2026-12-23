using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Manages chart ownership transfer offers.</summary>
    public sealed class ChartTransfersApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal ChartTransfersApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads the owner’s pending transfer and verification token.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The management view or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<TransferInfo>> GetAsync(Guid chartId, CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync($"maichart/{chartId:D}/transfer", ProtocolJsonContext.Default.TransferInfo, cancellationToken);
        }

        /// <summary>Creates a chart ownership offer or returns an existing matching offer.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="userId">The recipient account identifier.</param>
        /// <param name="keepOriginalOwnerAsCoauthor">Whether to credit the original owner after transfer.</param>
        /// <param name="csrfToken">The verification token from this session’s corresponding management view or preview.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The invitation event ID on HTTP 201 or 200, or an error.</returns>
        /// <exception cref="ArgumentException">The account identifier or verification token is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<InvitationReceipt>> OfferAsync(Guid chartId, string userId,
            bool keepOriginalOwnerAsCoauthor, string csrfToken, CancellationToken cancellationToken = default)
        {
            var target = new InvitationTarget
            {
                UserId = ApiInput.Text(userId, nameof(userId)),
                KeepOriginalOwnerAsCoauthor = keepOriginalOwnerAsCoauthor
            };
            var request = InvitationRequests.Create(_transport, HttpMethod.Post, $"maichart/{chartId:D}/transfer", csrfToken);
            var json = ProtocolJsonContext.Default;
            request.Content = ApiJson.Content(target, json.InvitationTarget);
            return _transport.SendJsonAsync(request, json.InvitationReceipt, cancellationToken, HttpStatusCode.Created, HttpStatusCode.OK);
        }

        /// <summary>Searches for potential owners by case-sensitive username prefix.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="prefix">One to 24 characters of the username.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>Matching accounts in service order or a failure.</returns>
        /// <exception cref="ArgumentException">The prefix is blank or exceeds 24 characters.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserBrief[]>> SearchAsync(Guid chartId, string prefix,
            CancellationToken cancellationToken = default)
        {
            var path = InvitationRequests.Search($"maichart/{chartId:D}/transfer", prefix);
            return _transport.GetAsync(path, ProtocolJsonContext.Default.UserBriefs, cancellationToken);
        }

        /// <summary>Previews a chart ownership offer as its recipient without changing its state.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="eventId">The invitation event identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The recipient preview with its verification token or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<TransferPreview>> GetPreviewAsync(Guid chartId, Guid eventId,
            CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync($"maichart/{chartId:D}/transfer/{eventId:D}", ProtocolJsonContext.Default.TransferPreview, cancellationToken);
        }

        /// <summary>Accepts or rejects a chart ownership offer as its recipient.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="eventId">The invitation event identifier.</param>
        /// <param name="decision">The ticket and explicit recipient choice.</param>
        /// <param name="csrfToken">The verification token from this session’s corresponding management view or preview.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The result of submitting the decision.</returns>
        /// <exception cref="ArgumentException">The decision is null or the verification token is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> DecideAsync(Guid chartId, Guid eventId, InvitationDecision decision, string csrfToken,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(decision, nameof(decision));
            var request = InvitationRequests.Create(_transport, HttpMethod.Post,
                $"maichart/{chartId:D}/transfer/{eventId:D}/decision", csrfToken);
            request.Content = ApiJson.Content(decision, ProtocolJsonContext.Default.InvitationDecision);
            return _transport.SendEmptyAsync(request, HttpStatusCode.NoContent, cancellationToken);
        }

        /// <summary>Asks the service to resend a pending ownership offer.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="eventId">The invitation event identifier.</param>
        /// <param name="csrfToken">The verification token from this session’s corresponding management view or preview.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>HTTP 202 when queued, or an error.</returns>
        /// <exception cref="ArgumentException">The verification token is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> ResendAsync(Guid chartId, Guid eventId, string csrfToken,
            CancellationToken cancellationToken = default)
        {
            var request = InvitationRequests.Create(_transport, HttpMethod.Post,
                $"maichart/{chartId:D}/transfer/{eventId:D}/resend", csrfToken);
            return _transport.SendEmptyAsync(request, HttpStatusCode.Accepted, cancellationToken);
        }

        /// <summary>Withdraws a pending chart transfer as its owner.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="eventId">The invitation event identifier.</param>
        /// <param name="csrfToken">The verification token from this session’s corresponding management view or preview.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The result of the removal.</returns>
        /// <exception cref="ArgumentException">The verification token is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> WithdrawAsync(Guid chartId, Guid eventId, string csrfToken,
            CancellationToken cancellationToken = default)
        {
            var request = InvitationRequests.Create(_transport, HttpMethod.Delete,
                $"maichart/{chartId:D}/transfer/{eventId:D}", csrfToken);
            return _transport.SendEmptyAsync(request, HttpStatusCode.NoContent, cancellationToken);
        }
    }
}
