using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Sends one request at a time per call. Policies such as retries and caching belong to the caller.</summary>
    internal sealed class ApiTransport : IDisposable
    {
        /// <summary>Provides PATCH on Unity IL2CPP runtimes where the framework property throws.</summary>
        internal static HttpMethod PatchMethod { get; } = new HttpMethod("PATCH");

        /// <summary>Resolves paths under the configured proxy prefix.</summary>
        private readonly Uri _root;

        /// <summary>Sends requests using the host's session handler.</summary>
        private readonly HttpClient _client;

        /// <summary>Indicates whether this transport created the HTTP client.</summary>
        private readonly bool _ownsClient;

        /// <summary>Stops new requests after the owning SDK client is disposed.</summary>
        private volatile bool _disposed;

        /// <summary>Creates a transport without changing caller-provided client settings.</summary>
        /// <param name="root">The normalized API root with a trailing slash.</param>
        /// <param name="client">The external client, or null for a private cookie session.</param>
        internal ApiTransport(Uri root, HttpClient? client)
        {
            _root = root;
            _ownsClient = client is null;
            _client = client ?? new HttpClient(new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = true,
                CookieContainer = new CookieContainer()
            });
        }

        /// <summary>Gets the underlying sender while this transport is alive.</summary>
        /// <exception cref="ObjectDisposedException">The SDK client has been disposed.</exception>
        internal HttpClient Client
        {
            get
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(MajdataNetClient));
                }
                return _client;
            }
        }

        /// <summary>Resolves a relative protocol route.</summary>
        /// <param name="path">A relative route with its query already encoded.</param>
        /// <returns>The endpoint URI.</returns>
        /// <exception cref="UriFormatException">The route is invalid.</exception>
        internal Uri Resolve(string path)
        {
            return new Uri(_root, path);
        }

        /// <summary>Constructs a request and transfers ownership of its content to the request.</summary>
        /// <param name="method">The HTTP verb.</param>
        /// <param name="path">The relative route.</param>
        /// <param name="content">The optional request body.</param>
        /// <returns>A request owned by the send operation.</returns>
        internal HttpRequestMessage Request(HttpMethod method, string path, HttpContent? content = null)
        {
            return new HttpRequestMessage(method, Resolve(path))
            {
                Content = content
            };
        }

        /// <summary>Gets a typed JSON resource with status 200.</summary>
        /// <typeparam name="T">The response type.</typeparam>
        /// <param name="path">The relative route.</param>
        /// <param name="type">The generated metadata.</param>
        /// <param name="token">Cancels the request.</param>
        /// <returns>The decoded resource or an error.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        internal Task<ApiResult<T>> GetAsync<T>(string path, JsonTypeInfo<T> type, CancellationToken token) where T : class
        {
            return SendJsonAsync(Request(HttpMethod.Get, path), type, token);
        }

        /// <summary>Sends a request whose success payload is plain text or a negotiated JSON string.</summary>
        /// <param name="request">The request owned by this call.</param>
        /// <param name="token">Cancels the request.</param>
        /// <returns>The response text or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        internal Task<ApiResult<string>> SendTextAsync(HttpRequestMessage request, CancellationToken token)
        {
            request.Headers.Accept.ParseAdd("text/plain");
            return SendAsync(request, static (response, bytes) =>
            {
                RequireStatus(response, HttpStatusCode.OK);
                var mediaType = response.Content?.Headers.ContentType?.MediaType;
                var text = string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase)
                    ? ApiJson.Read(bytes, ProtocolJsonContext.Default.String)
                    : new UTF8Encoding(false, true).GetString(bytes);
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new JsonException("A nonempty text response was expected.");
                }
                return text;
            }, token);
        }

        /// <summary>Sends a request expecting one JSON value at the specified status code.</summary>
        /// <typeparam name="T">The response type.</typeparam>
        /// <param name="request">The request owned by this call.</param>
        /// <param name="type">The generated metadata.</param>
        /// <param name="token">Cancels the request.</param>
        /// <param name="expected">The contract's success status.</param>
        /// <param name="alternate">Another accepted status for an idempotent create.</param>
        /// <param name="mayChangeState">Set to false for read-only POST requests.</param>
        /// <returns>The decoded response or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        internal Task<ApiResult<T>> SendJsonAsync<T>(HttpRequestMessage request, JsonTypeInfo<T> type,
            CancellationToken token, HttpStatusCode expected = HttpStatusCode.OK, HttpStatusCode? alternate = null,
            bool? mayChangeState = null) where T : class
        {
            return SendAsync(request, (response, bytes) =>
            {
                RequireStatus(response, expected, alternate);
                return ApiJson.Read(bytes, type);
            }, token, mayChangeState);
        }

        /// <summary>Sends a request that succeeds without a JSON payload.</summary>
        /// <param name="request">The request owned by this call.</param>
        /// <param name="expected">The contract's success status.</param>
        /// <param name="token">Cancels the request.</param>
        /// <param name="alternate">A second accepted success status, when supported.</param>
        /// <returns>The operation outcome without a payload.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        internal async Task<ApiResult> SendEmptyAsync(HttpRequestMessage request, HttpStatusCode expected, CancellationToken token,
            HttpStatusCode? alternate = null)
        {
            return await SendAsync(request, (response, _) =>
            {
                RequireStatus(response, expected, alternate);
                return string.Empty;
            }, token).ConfigureAwait(false);
        }

        /// <summary>Buffers a small API response and runs the endpoint-specific reader only on success.</summary>
        /// <typeparam name="T">The parsed value type.</typeparam>
        /// <param name="request">The request disposed by this call.</param>
        /// <param name="read">Reads a successful response before disposal.</param>
        /// <param name="token">Cancels the operation.</param>
        /// <param name="mayChangeState">Whether a lost response could hide a completed operation. Defaults to true for non-GET requests.</param>
        /// <returns>The result of the single request.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        /// <exception cref="ObjectDisposedException">The client has been disposed.</exception>
        internal async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request, Func<HttpResponseMessage, byte[], T> read,
            CancellationToken token, bool? mayChangeState = null) where T : class
        {
            var changesState = mayChangeState ?? (request.Method != HttpMethod.Get);
            HttpResponseMessage? response = null;
            using (request)
            {
                try
                {
                    token.ThrowIfCancellationRequested();
                    response = await Client.SendAsync(request, HttpCompletionOption.ResponseContentRead, token).ConfigureAwait(false);
                    var body = response.Content is null
                        ? Array.Empty<byte>()
                        : await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    if (!response.IsSuccessStatusCode)
                    {
                        return new ApiResult<T>(response, ErrorReader.Read(response, body, changesState));
                    }
                    return new ApiResult<T>(response, read(response, body));
                }
                catch (Exception exception) when (ErrorReader.CanHandle(exception))
                {
                    token.ThrowIfCancellationRequested();
                    return new ApiResult<T>(response, ErrorReader.FromException(exception, changesState));
                }
                finally
                {
                    response?.Dispose();
                }
            }
        }

        /// <summary>Checks an endpoint's expected success status before decoding the body.</summary>
        /// <param name="response">A successful HTTP response.</param>
        /// <param name="expected">The primary success status.</param>
        /// <param name="alternate">An alternative success status, when supported.</param>
        /// <exception cref="JsonException">The status is unexpected for the endpoint.</exception>
        internal static void RequireStatus(HttpResponseMessage response, HttpStatusCode expected, HttpStatusCode? alternate = null)
        {
            if (response.StatusCode != expected && response.StatusCode != alternate)
            {
                throw new JsonException("Unexpected success status.");
            }
        }

        /// <summary>Closes only a private session, leaving any host-provided client intact.</summary>
        public void Dispose()
        {
            _disposed = true;
            if (_ownsClient)
            {
                _client.Dispose();
            }
        }
    }
}
