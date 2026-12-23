using MajdataNet.Client.Internal;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Constructs resource addresses and opens streams without buffering complete files.</summary>
    public sealed class FilesApi
    {
        /// <summary>Limits the number of manually followed redirects.</summary>
        private const int MaxRedirects = 5;

        /// <summary>Sends the initial API request with the current session.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Sends fresh requests to public file URLs without copying session headers.</summary>
        private readonly HttpClient _downloads;

        /// <summary>Creates the streaming API.</summary>
        /// <param name="transport">The API transport.</param>
        /// <param name="downloads">A separate anonymous transfer client.</param>
        internal FilesApi(ApiTransport transport, HttpClient downloads)
        {
            _transport = transport;
            _downloads = downloads;
        }

        /// <summary>Builds an avatar address without sending a request.</summary>
        /// <param name="avatarId">The raw avatar identifier, including the special value default.</param>
        /// <returns>The escaped API address.</returns>
        /// <exception cref="ArgumentException">The avatar identifier is blank or a dot segment.</exception>
        public Uri GetAvatarUri(string avatarId)
        {
            if (string.IsNullOrWhiteSpace(avatarId) || avatarId is "." or "..")
            {
                throw new ArgumentException("An avatar identifier is required.", nameof(avatarId));
            }
            return _transport.Resolve("avatar/" + Uri.EscapeDataString(avatarId));
        }

        /// <summary>Builds the chart text API address so the server can record the download.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="download">True only for an explicit download, not game loading.</param>
        /// <returns>The chart text API URI.</returns>
        public Uri GetChartUri(Guid chartId, bool download = false)
        {
            var path = $"maichart/{chartId:D}/chart";
            return _transport.Resolve(download ? path + "?intent=download" : path);
        }

        /// <summary>Builds the music API address.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <returns>The track API URI.</returns>
        public Uri GetTrackUri(Guid chartId)
        {
            return _transport.Resolve($"maichart/{chartId:D}/track");
        }

        /// <summary>Builds the cover API address.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="fullImage">Whether the original image is preferred to a thumbnail.</param>
        /// <returns>The cover API URI.</returns>
        public Uri GetImageUri(Guid chartId, bool fullImage = false)
        {
            var path = $"maichart/{chartId:D}/image";
            return _transport.Resolve(fullImage ? path + "?fullImage=true" : path);
        }

        /// <summary>Builds the background video API address.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <returns>The video API URI.</returns>
        public Uri GetVideoUri(Guid chartId)
        {
            return _transport.Resolve($"maichart/{chartId:D}/video");
        }

        /// <summary>Builds an avatar endpoint URI by username.</summary>
        /// <param name="username">The unescaped account name.</param>
        /// <returns>The absolute API URI.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        public Uri GetAccountIconUri(string username)
        {
            return _transport.Resolve("account/icon?username=" + Uri.EscapeDataString(ApiInput.Text(username, nameof(username))));
        }

        /// <summary>Builds the catch-all path of an event banner, preserving its directory separator.</summary>
        /// <param name="imageKey">The image key returned by the upload endpoint.</param>
        /// <returns>The API address of the banner.</returns>
        /// <exception cref="ArgumentException">The image key contains a blank or dot segment.</exception>
        public Uri GetEventImageUri(string imageKey)
        {
            var segments = ApiInput.Text(imageKey, nameof(imageKey)).Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                segments[i] = ApiInput.Segment(segments[i], nameof(imageKey));
            }
            return _transport.Resolve("eventimage/" + string.Join("/", segments));
        }

        /// <summary>Opens an avatar without decoding it as an engine-specific image.</summary>
        /// <param name="avatarId">The unescaped avatar identifier.</param>
        /// <param name="cancellationToken">Cancels opening the stream.</param>
        /// <returns>A caller-owned download on success, or a failure.</returns>
        /// <exception cref="ArgumentException">The avatar identifier is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenAvatarAsync(string avatarId, CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetAvatarUri(avatarId), null, cancellationToken);
        }

        /// <summary>Opens the chart text through the counted API route without replaying the request.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="download">True only for an explicit user download.</param>
        /// <param name="range">The requested byte range, or null for the full file.</param>
        /// <param name="cancellationToken">Cancels opening the stream.</param>
        /// <returns>A caller-owned download on success, or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenChartAsync(Guid chartId, bool download = false, RangeHeaderValue? range = null,
            CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetChartUri(chartId, download), range, cancellationToken);
        }

        /// <summary>Opens the audio track for streaming or resumption.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="range">The requested byte range, or null for the full track.</param>
        /// <param name="cancellationToken">Cancels opening the stream.</param>
        /// <returns>A caller-owned download on success, or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenTrackAsync(Guid chartId, RangeHeaderValue? range = null,
            CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetTrackUri(chartId), range, cancellationToken);
        }

        /// <summary>Opens a cover image.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="fullImage">Whether to request the original image first.</param>
        /// <param name="range">The requested byte range, or null for the full image.</param>
        /// <param name="cancellationToken">Cancels opening the stream.</param>
        /// <returns>A caller-owned download on success, or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenImageAsync(Guid chartId, bool fullImage = false, RangeHeaderValue? range = null,
            CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetImageUri(chartId, fullImage), range, cancellationToken);
        }

        /// <summary>Opens the background video for streaming or resumption.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="range">The requested byte range, or null for the full video.</param>
        /// <param name="cancellationToken">Cancels opening the stream.</param>
        /// <returns>A caller-owned download on success, or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenVideoAsync(Guid chartId, RangeHeaderValue? range = null,
            CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetVideoUri(chartId), range, cancellationToken);
        }

        /// <summary>Opens the avatar of a named account.</summary>
        /// <param name="username">The unescaped account name.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A caller-owned download or a failure.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenAccountIconAsync(string username,
            CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetAccountIconUri(username), null, cancellationToken);
        }

        /// <summary>Opens an event banner using its storage key.</summary>
        /// <param name="imageKey">The key provided by the service.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A caller-owned download or a failure.</returns>
        /// <exception cref="ArgumentException">The image key contains a blank or dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ResourceDownload>> OpenEventImageAsync(string imageKey,
            CancellationToken cancellationToken = default)
        {
            return OpenAsync(GetEventImageUri(imageKey), null, cancellationToken);
        }

        /// <summary>Follows file redirects using new anonymous requests and retains only the requested range.</summary>
        /// <param name="uri">The initial API URI.</param>
        /// <param name="range">The optional byte range.</param>
        /// <param name="token">Cancels opening the stream.</param>
        /// <returns>A download that owns the final response or an error with all responses disposed.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        private async Task<ApiResult<ResourceDownload>> OpenAsync(Uri uri, RangeHeaderValue? range, CancellationToken token)
        {
            string? hash = null;
            var client = _transport.Client;
            for (var hop = 0; ; hop++)
            {
                HttpResponseMessage? response = null;
                try
                {
                    token.ThrowIfCancellationRequested();
                    using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                    request.Headers.Range = range;
                    response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    if (hash is null && response.Headers.TryGetValues("hash", out var hashes))
                    {
                        foreach (var value in hashes)
                        {
                            hash = value;
                            break;
                        }
                    }
                    if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
                    {
                        if (hop >= MaxRedirects || response.Headers.Location is not { } location
                            || !Uri.TryCreate(uri, location, out var target)
                            || (target.Scheme != Uri.UriSchemeHttps && target.Scheme != Uri.UriSchemeHttp)
                            || (uri.Scheme == Uri.UriSchemeHttps && target.Scheme != Uri.UriSchemeHttps)
                            || target.UserInfo.Length != 0)
                        {
                            var error = new ApiError(ApiErrorKind.InvalidResponse, "Invalid or excessive resource redirect.");
                            return new ApiResult<ResourceDownload>(response, error);
                        }
                        uri = target;
                        client = _downloads;
                        continue;
                    }
                    if (!response.IsSuccessStatusCode)
                    {
                        var errorBody = await ReadErrorAsync(response, token).ConfigureAwait(false);
                        return new ApiResult<ResourceDownload>(response, ErrorReader.Read(response, errorBody, false));
                    }
                    if (response.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.PartialContent) || response.Content is null)
                    {
                        return new ApiResult<ResourceDownload>(response, new ApiError(ApiErrorKind.InvalidResponse, "Missing file content."));
                    }
                    var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    var download = new ResourceDownload(response, stream, hash);
                    var result = new ApiResult<ResourceDownload>(response, download);
                    response = null;
                    return result;
                }
                catch (Exception exception) when (ErrorReader.CanHandle(exception))
                {
                    token.ThrowIfCancellationRequested();
                    return new ApiResult<ResourceDownload>(response, ErrorReader.FromException(exception, false));
                }
                finally
                {
                    response?.Dispose();
                }
            }
        }

        /// <summary>Bounds diagnostic reads on failed file requests.</summary>
        /// <param name="response">The failed response.</param>
        /// <param name="token">Cancels diagnostic reads.</param>
        /// <returns>At most sixteen KiB of the error body.</returns>
        /// <exception cref="OperationCanceledException">The read was canceled.</exception>
        /// <exception cref="System.IO.IOException">The body could not be read.</exception>
        private static async Task<ReadOnlyMemory<byte>> ReadErrorAsync(HttpResponseMessage response, CancellationToken token)
        {
            const int Limit = 16 * 1024;
            if (response.Content is null || response.Content.Headers.ContentLength is 0 or > Limit)
            {
                return ReadOnlyMemory<byte>.Empty;
            }
            var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            var buffer = new byte[Limit];
            var offset = 0;
            while (offset < Limit)
            {
                var read = await stream.ReadAsync(buffer, offset, Limit - offset, token).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }
                offset += read;
            }
            return buffer.AsMemory(0, offset);
        }
    }
}
