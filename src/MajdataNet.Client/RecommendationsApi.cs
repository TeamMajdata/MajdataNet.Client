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
    /// <summary>Reads a recommendation snapshot and reports impressions on the background channel.</summary>
    public sealed class RecommendationsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal RecommendationsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads one zero-based page of the game feed for the current account.</summary>
        /// <param name="page">A page from zero through 100.</param>
        /// <param name="pageSize">A page size from one through 100.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The charts in snapshot order. A short page ends the feed.</returns>
        /// <exception cref="ArgumentOutOfRangeException">A paging argument is out of range.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Chart[]>> GetFeedAsync(int page = 0, int pageSize = 30, CancellationToken cancellationToken = default)
        {
            return GetFeedAsync(RecommendationSource.PlayFeed, page, pageSize, cancellationToken);
        }

        /// <summary>Reads the current user's recommendations on a specified surface.</summary>
        /// <param name="source">The game or web feed.</param>
        /// <param name="page">A page from zero through 100.</param>
        /// <param name="pageSize">A page size from one through 100.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>A page of charts or a failure.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The source is not a feed or a paging argument is out of range.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Chart[]>> GetFeedAsync(RecommendationSource source, int page, int pageSize,
            CancellationToken cancellationToken = default)
        {
            return ReadFeedAsync(source, page, pageSize, null, cancellationToken);
        }

        /// <summary>Requests a feed while asking the server to verify the signed-in account ID.</summary>
        /// <param name="userId">The expected account ID. The service rejects a different account.</param>
        /// <param name="source">The game or web feed.</param>
        /// <param name="page">A zero-based page number up to 100.</param>
        /// <param name="pageSize">A page size from one through 100.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The matching feed or a failure if the session belongs to another account.</returns>
        /// <exception cref="ArgumentException">The user ID, source or paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Chart[]>> GetFeedForUserAsync(string userId,
            RecommendationSource source = RecommendationSource.PlayFeed, int page = 0, int pageSize = 30,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Text(userId, nameof(userId));
            return ReadFeedAsync(source, page, pageSize, userId, cancellationToken);
        }

        /// <summary>Reports one batch of game feed impressions.</summary>
        /// <param name="chartHashes">One to 100 chart hashes.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The outcome of the report, normally HTTP 204.</returns>
        /// <exception cref="ArgumentException">The batch size is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> ReportImpressionsAsync(string[] chartHashes, CancellationToken cancellationToken = default)
        {
            return ReportImpressionsAsync(RecommendationSource.PlayFeed, chartHashes, cancellationToken);
        }

        /// <summary>Reports a batch of impressions once on the original recommendation surface.</summary>
        /// <param name="source">The same source that produced these recommendations.</param>
        /// <param name="chartHashes">One to 100 chart hashes.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The outcome of the report, normally HTTP 204.</returns>
        /// <exception cref="ArgumentException">The source or batch size is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> ReportImpressionsAsync(RecommendationSource source, string[] chartHashes,
            CancellationToken cancellationToken = default)
        {
            if (chartHashes is not { Length: >= 1 and <= 100 })
            {
                throw new ArgumentException("An impression batch must contain 1 to 100 hashes.", nameof(chartHashes));
            }
            var report = new ImpressionReport
            {
                Source = SourceName(source),
                ChartHashes = chartHashes
            };
            var content = ApiJson.Content(report, ProtocolJsonContext.Default.ImpressionReport);
            var request = _transport.Request(HttpMethod.Post, "recommend/impressions", content);
            return _transport.SendEmptyAsync(request, HttpStatusCode.NoContent, cancellationToken);
        }

        /// <summary>Lists charts related to a source chart.</summary>
        /// <param name="hash">The original Base64 chart hash, without URL encoding.</param>
        /// <param name="limit">The requested limit from one through fifty.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>Related charts in recommendation order or an error.</returns>
        /// <exception cref="ArgumentException">The hash is blank or the limit is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Chart[]>> GetRelatedAsync(string hash, int limit = 20,
            CancellationToken cancellationToken = default)
        {
            if (limit is < 1 or > 50)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }
            var path = new QueryString("recommend/song");
            path.Add("hash", ApiInput.Text(hash, nameof(hash)));
            path.Add("limit", limit);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.Charts, cancellationToken);
        }

        /// <summary>Builds a feed request with an optional expected account identifier.</summary>
        /// <param name="source">The game or web feed.</param>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="userId">The account to verify or null for the current session.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The matching charts or a failure.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The source or paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        private Task<ApiResult<Chart[]>> ReadFeedAsync(RecommendationSource source, int page, int pageSize,
            string? userId, CancellationToken cancellationToken)
        {
            if (source == RecommendationSource.Related)
            {
                throw new ArgumentOutOfRangeException(nameof(source));
            }
            if (page is < 0 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(page));
            }
            if (pageSize is < 1 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(pageSize));
            }
            var path = new QueryString("recommend/feed");
            path.Add("userId", userId);
            path.Add("source", SourceName(source));
            path.Add("page", page);
            path.Add("pageSize", pageSize);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.Charts, cancellationToken);
        }

        /// <summary>Converts a surface to the same wire value in queries and request bodies.</summary>
        /// <param name="source">The recommendation surface.</param>
        /// <returns>The service name of the source.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The source is not defined.</exception>
        private static string SourceName(RecommendationSource source)
        {
            return source switch
            {
                RecommendationSource.PlayFeed => "play-feed",
                RecommendationSource.Feed => "feed",
                RecommendationSource.Related => "related",
                _ => throw new ArgumentOutOfRangeException(nameof(source))
            };
        }
    }
}
