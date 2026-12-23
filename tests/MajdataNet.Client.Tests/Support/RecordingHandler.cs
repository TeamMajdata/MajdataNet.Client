using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests.Support
{
    /// <summary>Records requests before disposal and returns synthetic responses without sockets.</summary>
    internal sealed class RecordingHandler : HttpMessageHandler
    {
        /// <summary>Stores captured requests from concurrent calls.</summary>
        private readonly ConcurrentQueue<RecordedRequest> _requests = new();

        /// <summary>Stores the next response for each deterministic request.</summary>
        private readonly ConcurrentQueue<HttpResponseMessage> _responses = new();

        /// <summary>Gets a snapshot in the order the calls reached the handler.</summary>
        public RecordedRequest[] Requests => _requests.ToArray();

        /// <summary>Gets or sets a dynamic responder for ordering, transport and cancellation tests.</summary>
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>? Respond { get; set; }

        /// <summary>Queues an HTTP response for one request.</summary>
        /// <param name="status">The HTTP status.</param>
        /// <param name="body">An optional UTF-8 response body.</param>
        /// <param name="type">The body media type.</param>
        /// <returns>The queued response so the test can set headers.</returns>
        public HttpResponseMessage Enqueue(HttpStatusCode status, string? body = null, string type = "application/json")
        {
            var response = new HttpResponseMessage(status);
            if (body is not null)
            {
                response.Content = new StringContent(body, Encoding.UTF8, type);
            }
            _responses.Enqueue(response);
            return response;
        }

        /// <summary>Checks that exactly one call reached this channel with the expected method and path.</summary>
        /// <param name="method">The expected verb.</param>
        /// <param name="path">The expected path and query, including the leading slash.</param>
        /// <returns>The recorded request.</returns>
        public RecordedRequest Single(HttpMethod method, string path)
        {
            var request = Assert.Single(Requests);
            Assert.Equal(method, request.Method);
            Assert.Equal(path, request.Uri.PathAndQuery);
            return request;
        }

        /// <summary>Snapshots the request and invokes the configured responder.</summary>
        /// <param name="request">The outbound request.</param>
        /// <param name="cancellationToken">The caller or timeout token.</param>
        /// <returns>A synthetic response.</returns>
        /// <exception cref="InvalidOperationException">An unexpected request was made.</exception>
        /// <exception cref="OperationCanceledException">The request was canceled.</exception>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            _requests.Enqueue(new RecordedRequest(request, text));
            if (Respond is not null)
            {
                return await Respond(request, cancellationToken);
            }
            if (!_responses.TryDequeue(out var response))
            {
                throw new InvalidOperationException($"Unexpected {request.Method} {request.RequestUri?.AbsolutePath}.");
            }
            return response;
        }

        /// <summary>Releases unused fixture responses.</summary>
        /// <param name="disposing">Whether managed objects should be disposed.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                while (_responses.TryDequeue(out var response))
                {
                    response.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
