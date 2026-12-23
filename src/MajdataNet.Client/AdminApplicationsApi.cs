using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Reviews event applications as an administrator.</summary>
    public sealed class AdminApplicationsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal AdminApplicationsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Lists event applications from all organizers.</summary>
        /// <param name="statuses">The matching states, or null to include every state.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The matching applications or an error.</returns>
        /// <exception cref="ArgumentException">An application status is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication[]>> ListAsync(ApplicationStatus[]? statuses = null,
            CancellationToken cancellationToken = default)
        {
            var path = EventRequests.Applications("admin/event/applications", statuses);
            return _transport.GetAsync(path, ProtocolJsonContext.Default.EventApplications, cancellationToken);
        }

        /// <summary>Reads one application visible to an administrator.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The application or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> GetAsync(string applicationId,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(applicationId, nameof(applicationId));
            return _transport.GetAsync($"admin/event/applications/{id}", ProtocolJsonContext.Default.EventApplication, cancellationToken);
        }

        /// <summary>Approves a pending application and publishes its event.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="note">An optional note of at most 500 characters after trimming.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The reviewed application or an error.</returns>
        /// <exception cref="ArgumentException">The identifier or note is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> ApproveAsync(string applicationId, string? note = null,
            CancellationToken cancellationToken = default)
        {
            return ReviewAsync(applicationId, "approve", note, cancellationToken);
        }

        /// <summary>Declines a pending application without publishing it.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="note">An optional note of at most 500 characters after trimming.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The reviewed application or an error.</returns>
        /// <exception cref="ArgumentException">The identifier or note is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> RejectAsync(string applicationId, string? note = null,
            CancellationToken cancellationToken = default)
        {
            return ReviewAsync(applicationId, "reject", note, cancellationToken);
        }

        /// <summary>Submits a review, omitting the body when there is no note.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="action">The review action.</param>
        /// <param name="note">The optional note.</param>
        /// <param name="token">Cancels the request.</param>
        /// <returns>The reviewed application or an error.</returns>
        /// <exception cref="ArgumentException">The identifier or note is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        private Task<ApiResult<EventApplication>> ReviewAsync(string applicationId, string action, string? note, CancellationToken token)
        {
            var id = ApiInput.Segment(applicationId, nameof(applicationId));
            note = note?.Trim();
            if (note?.Length > 500)
            {
                throw new ArgumentOutOfRangeException(nameof(note));
            }
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, $"admin/event/applications/{id}/{action}");
            if (!string.IsNullOrEmpty(note))
            {
                request.Content = ApiJson.Content(new ReviewRequest { Note = note }, json.ReviewRequest);
            }
            return _transport.SendJsonAsync(request, json.EventApplication, token);
        }
    }
}
