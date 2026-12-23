using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Publishes administrative notifications and broadcasts.</summary>
    public sealed class AdminMessagesApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal AdminMessagesApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Publishes a site-wide administrator announcement.</summary>
        /// <param name="content">The text, up to 4000 characters after trimming.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The sender’s view of the created message on HTTP 201 or a failure.</returns>
        /// <exception cref="ArgumentException">The message body is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Message>> BroadcastAsync(string content, CancellationToken cancellationToken = default)
        {
            return MessageSender.SendAsync(_transport, "admin/messages/broadcast", content, cancellationToken);
        }

        /// <summary>Sends an administrator notification to a single account.</summary>
        /// <param name="recipientId">The recipient account identifier.</param>
        /// <param name="content">The text, up to 4000 characters after trimming.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The sender’s view of the created message on HTTP 201 or a failure.</returns>
        /// <exception cref="ArgumentException">The recipient identifier or message body is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Message>> NotifyAsync(string recipientId, string content,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(recipientId, nameof(recipientId));
            return MessageSender.SendAsync(_transport, $"admin/messages/notifications/{id}", content, cancellationToken);
        }
    }
}
