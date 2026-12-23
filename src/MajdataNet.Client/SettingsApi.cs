using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Exchanges the signed-in account’s settings as raw UTF-8 JSON documents.</summary>
    public sealed class SettingsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal SettingsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>The service limit in UTF-8 bytes.</summary>
        public const int MaxDocumentBytes = 1024 * 1024;

        /// <summary>Decodes raw text without silently replacing invalid UTF-8.</summary>
        private static readonly UTF8Encoding s_utf8 = new(false, true);

        /// <summary>Retrieves the original document as text, preserving an empty object and whitespace.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The raw settings text or a failure. A missing document is returned by the service as an empty object.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<string>> GetRawAsync(CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Get, "account/gamesetting");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain"));
            return _transport.SendAsync(request, static (response, body) =>
            {
                ApiTransport.RequireStatus(response, HttpStatusCode.OK);
                return s_utf8.GetString(body);
            }, cancellationToken);
        }

        /// <summary>Stores the original JSON text without wrapping it in a JSON string.</summary>
        /// <param name="json">A complete UTF-8 encodable document of at most one MiB. JSON syntax is validated by the service.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The receipt containing the Base64 document, or the service's error.</returns>
        /// <exception cref="ArgumentException">The document is empty, too large or contains invalid UTF-16.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<SettingsReceipt>> SaveRawAsync(string json, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(json) || s_utf8.GetByteCount(json) > MaxDocumentBytes)
            {
                throw new ArgumentException("Provide a nonempty document of at most 1 MiB in UTF-8.", nameof(json));
            }
            var content = new StringContent(json, s_utf8, "application/json");
            var request = _transport.Request(HttpMethod.Post, "account/gamesetting", content);
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.SettingsReceipt, cancellationToken);
        }
    }
}
