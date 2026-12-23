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
    /// <summary>Reads the inbox and sends personal messages.</summary>
    public sealed class MessagesApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal MessagesApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Lists visible messages without marking them as read.</summary>
        /// <param name="before">The last ID on the preceding page, excluded from this page.</param>
        /// <param name="limit">The page size from 1 to 100.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>Messages in descending ID order, an empty page at the end, or a failure.</returns>
        /// <exception cref="ArgumentException">The cursor is blank or the limit is out of range.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Message[]>> ListAsync(string? before = null, int limit = 20,
            CancellationToken cancellationToken = default)
        {
            if (limit is < 1 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }
            var path = new QueryString("messages");
            if (before is not null)
            {
                path.Add("before", ApiInput.Text(before, nameof(before)));
            }
            path.Add("limit", limit);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.Messages, cancellationToken);
        }

        /// <summary>Sends a private message to another account.</summary>
        /// <param name="recipientId">The recipient account identifier.</param>
        /// <param name="content">The text, up to 4000 characters after trimming.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The sender’s view of the created message on HTTP 201 or a failure.</returns>
        /// <exception cref="ArgumentException">The recipient identifier or message body is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Message>> SendPrivateAsync(string recipientId, string content,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(recipientId, nameof(recipientId));
            return MessageSender.SendAsync(_transport, $"messages/private/{id}", content, cancellationToken);
        }

        /// <summary>Acknowledges one incoming message for the current account.</summary>
        /// <param name="messageId">The received message identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>HTTP 204 on success or a failure.</returns>
        /// <exception cref="ArgumentException">The message identifier is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> MarkReadAsync(string messageId, CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(messageId, nameof(messageId));
            var request = _transport.Request(HttpMethod.Put, $"messages/{id}/read");
            return _transport.SendEmptyAsync(request, HttpStatusCode.NoContent, cancellationToken);
        }
    }
}
