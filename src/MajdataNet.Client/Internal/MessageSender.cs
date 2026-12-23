using MajdataNet.Client.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Encodes the shared request body for private messages and administrator notices.</summary>
    internal static class MessageSender
    {
        /// <summary>Sends an outgoing message once.</summary>
        /// <param name="transport">The sending session.</param>
        /// <param name="path">The relative destination route.</param>
        /// <param name="content">The unescaped text to trim.</param>
        /// <param name="token">Cancels the request.</param>
        /// <returns>The sent message or a failure.</returns>
        /// <exception cref="ArgumentException">The message is empty or exceeds 4000 UTF-16 code units.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        internal static Task<ApiResult<Message>> SendAsync(ApiTransport transport, string path, string content, CancellationToken token)
        {
            var text = ApiInput.Text(content, nameof(content)).Trim();
            if (text.Length > 4000)
            {
                throw new ArgumentOutOfRangeException(nameof(content));
            }
            var message = new MessageRequest
            {
                Content = text
            };
            var json = ProtocolJsonContext.Default;
            var request = transport.Request(HttpMethod.Post, path, ApiJson.Content(message, json.MessageRequest));
            return transport.SendJsonAsync(request, json.Message, token, HttpStatusCode.Created);
        }
    }
}
