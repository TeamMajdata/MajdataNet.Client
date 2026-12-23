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
    /// <summary>Manages the current organizer’s event proposals.</summary>
    public sealed class EventApplicationsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal EventApplicationsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Lists event applications from the current organizer.</summary>
        /// <param name="statuses">The matching states, or null to include every state.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The matching applications or an error.</returns>
        /// <exception cref="ArgumentException">An application status is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication[]>> ListAsync(ApplicationStatus[]? statuses = null,
            CancellationToken cancellationToken = default)
        {
            var path = EventRequests.Applications("event/applications", statuses);
            return _transport.GetAsync(path, ProtocolJsonContext.Default.EventApplications, cancellationToken);
        }

        /// <summary>Reads one application visible to its organizer.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The application or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> GetAsync(string applicationId,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(applicationId, nameof(applicationId));
            return _transport.GetAsync($"event/applications/{id}", ProtocolJsonContext.Default.EventApplication, cancellationToken);
        }

        /// <summary>Proposes creating or replacing an event.</summary>
        /// <param name="kind">The operation to request on approval.</param>
        /// <param name="draft">The complete event fields.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The submitted application and its location on HTTP 201 or an error.</returns>
        /// <exception cref="ArgumentException">The draft or application kind is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> SubmitAsync(ApplicationKind kind, EventDraft draft,
            CancellationToken cancellationToken = default)
        {
            if (kind is not (ApplicationKind.Create or ApplicationKind.Update))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }
            EventRequests.Validate(draft, requireId: true);
            var submission = new ApplicationSubmission
            {
                Kind = kind,
                Event = draft
            };
            var json = ProtocolJsonContext.Default;
            var content = ApiJson.Content(submission, json.ApplicationSubmission);
            var request = _transport.Request(HttpMethod.Post, "event/applications", content);
            return _transport.SendJsonAsync(request, json.EventApplication, cancellationToken, HttpStatusCode.Created);
        }

        /// <summary>Replaces the proposed fields of an existing pending application.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="draft">The complete event fields.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The updated proposal or an error.</returns>
        /// <exception cref="ArgumentException">The application identifier or draft is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> ReplaceAsync(string applicationId, EventDraft draft,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(applicationId, nameof(applicationId));
            EventRequests.Validate(draft, requireId: false);
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Put, $"event/applications/{id}", ApiJson.Content(draft, json.EventDraft));
            return _transport.SendJsonAsync(request, json.EventApplication, cancellationToken);
        }

        /// <summary>Withdraws an application as its organizer.</summary>
        /// <param name="applicationId">The application identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The withdrawn application or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventApplication>> WithdrawAsync(string applicationId,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(applicationId, nameof(applicationId));
            var request = _transport.Request(HttpMethod.Delete, $"event/applications/{id}");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.EventApplication, cancellationToken);
        }
    }
}
