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
    /// <summary>Reads public events, manages published content and uploads banners.</summary>
    public sealed class EventsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal EventsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Lists events visible to the public.</summary>
        /// <param name="query">Optional type, category and status filters.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The matching events or a failure.</returns>
        /// <exception cref="ArgumentException">An event filter is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventInfo[]>> ListAsync(EventQuery? query = null,
            CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync(EventRequests.List(query), ProtocolJsonContext.Default.Events, cancellationToken);
        }

        /// <summary>Reads a published event.</summary>
        /// <param name="eventId">The public event identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The published event or a failure.</returns>
        /// <exception cref="ArgumentException">The event identifier is invalid or reserved.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventInfo>> GetAsync(string eventId, CancellationToken cancellationToken = default)
        {
            var id = EventRequests.Id(eventId);
            return _transport.GetAsync($"event/{id}", ProtocolJsonContext.Default.EventInfo, cancellationToken);
        }

        /// <summary>Publishes a new event as an administrator.</summary>
        /// <param name="draft">The complete event fields.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The event and its location on HTTP 201 or a failure.</returns>
        /// <exception cref="ArgumentException">The event identifier or draft is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventInfo>> CreateAsync(EventDraft draft, CancellationToken cancellationToken = default)
        {
            EventRequests.Validate(draft, requireId: true);
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, "event", ApiJson.Content(draft, json.EventDraft));
            return _transport.SendJsonAsync(request, json.EventInfo, cancellationToken, HttpStatusCode.Created);
        }

        /// <summary>Replaces a published event as an administrator, preserving its identifier.</summary>
        /// <param name="eventId">The public event identifier.</param>
        /// <param name="draft">The complete event fields.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The published replacement or a failure.</returns>
        /// <exception cref="ArgumentException">The draft is invalid or its identifier differs from the route.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventInfo>> ReplaceAsync(string eventId, EventDraft draft,
            CancellationToken cancellationToken = default)
        {
            var id = EventRequests.Id(eventId);
            EventRequests.Validate(draft, requireId: false);
            if (draft.Id is not null && draft.Id != id)
            {
                throw new ArgumentException("The identifier cannot be changed.", nameof(draft));
            }
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Put, $"event/{id}", ApiJson.Content(draft, json.EventDraft));
            return _transport.SendJsonAsync(request, json.EventInfo, cancellationToken);
        }

        /// <summary>Deletes a published event as an administrator.</summary>
        /// <param name="eventId">The public event identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The service status or a failure.</returns>
        /// <exception cref="ArgumentException">The identifier is invalid or reserved.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> DeleteAsync(string eventId, CancellationToken cancellationToken = default)
        {
            var id = EventRequests.Id(eventId);
            var request = _transport.Request(HttpMethod.Delete, $"event/{id}");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.ApiStatus, cancellationToken);
        }

        /// <summary>Uploads an event banner for use by an organizer or administrator.</summary>
        /// <param name="image">The caller-owned image to send under the image field.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The complete storage key or a failure.</returns>
        /// <exception cref="ArgumentNullException">The image is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<EventImage>> UploadImageAsync(UploadFile image,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(image, nameof(image));
            var form = new MultipartFormDataContent();
            UploadContent.Add(form, "image", image, cancellationToken);
            var request = _transport.Request(HttpMethod.Post, "eventimage", form);
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.EventImage, cancellationToken);
        }
    }
}
