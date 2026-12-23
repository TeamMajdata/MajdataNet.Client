using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Queries the chart catalog, file metadata and synchronization windows.</summary>
    public sealed class ChartsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal ChartsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Retrieves the ordinary unpaged catalog.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>All matching charts in server order, or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Chart[]>> ListAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("maichart/list", ProtocolJsonContext.Default.Charts, cancellationToken);
        }

        /// <summary>Retrieves a filtered or paged catalog.</summary>
        /// <param name="query">The search, sort and optional page parameters.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The matching charts in server order, or a failure.</returns>
        /// <exception cref="ArgumentNullException">The query is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The page is negative.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Chart[]>> ListAsync(ChartListQuery query, CancellationToken cancellationToken = default)
        {
            if (query is null)
            {
                throw new ArgumentNullException(nameof(query));
            }
            if (query.Page is < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(query), "Catalog pages start at zero.");
            }
            var path = new QueryString("maichart/list");
            path.Add("sort", query.Sort);
            path.Add("search", query.Search);
            if (query.Page is { } page)
            {
                path.Add("page", page);
            }
            if (query.IsRanking)
            {
                path.Add("isRanking", "true");
            }
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.Charts, cancellationToken);
        }

        /// <summary>Reads metadata and resource descriptors for a single chart.</summary>
        /// <param name="chartId">The requested chart identifier.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The matching chart or an error.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ChartInfo>> GetInfoAsync(Guid chartId, CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Get, $"maichart/{chartId:D}/info");
            return _transport.SendAsync(request, (response, body) =>
            {
                ApiTransport.RequireStatus(response, HttpStatusCode.OK);
                var info = ApiJson.Read(body, ProtocolJsonContext.Default.ChartInfo);
                if (info.Metadata?.Id != chartId)
                {
                    throw new JsonException("Unexpected chart identity.");
                }
                return info;
            }, cancellationToken);
        }

        /// <summary>Reads distinct chart details with bounded parallelism and default batch limits.</summary>
        /// <param name="chartIds">Chart identifiers in requested order.</param>
        /// <param name="cancellationToken">Cancels active and pending batches.</param>
        /// <returns>Found charts in first-occurrence order, omitting unknown IDs. No partial result is returned on failure.</returns>
        /// <exception cref="ArgumentNullException">The identifier list is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the operation.</exception>
        public Task<ApiResult<ChartInfo[]>> GetInfosAsync(IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken = default)
        {
            return GetInfosAsync(chartIds, new ChartBatchOptions(), cancellationToken);
        }

        /// <summary>Reads chart details in bounded batches. Even a completely missing batch may succeed with an empty array.</summary>
        /// <param name="chartIds">Chart identifiers in requested order.</param>
        /// <param name="options">Positive limits on batch size and active requests.</param>
        /// <param name="cancellationToken">Cancels active and pending batches.</param>
        /// <returns>The ordered aggregate, an empty local result for empty input, or a failed batch without partial data.</returns>
        /// <exception cref="ArgumentNullException">The identifier list or options are null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">A limit is not positive.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the operation.</exception>
        public async Task<ApiResult<ChartInfo[]>> GetInfosAsync(IReadOnlyList<Guid> chartIds, ChartBatchOptions options,
            CancellationToken cancellationToken = default)
        {
            if (chartIds is null)
            {
                throw new ArgumentNullException(nameof(chartIds));
            }
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            var size = options.BatchSize;
            var concurrency = options.MaxConcurrency;
            if (size < 1 || concurrency < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Both limits must be positive.");
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (chartIds.Count == 0)
            {
                return new ApiResult<ChartInfo[]>(Array.Empty<ChartInfo>(), null);
            }
            var ids = DistinctIds(chartIds, cancellationToken);
            var batchCount = 1 + ((ids.Count - 1) / size);
            if (batchCount == 1)
            {
                return await ReadBatchAsync(ids.ToArray(), cancellationToken).ConfigureAwait(false);
            }

            var batches = new ChartInfo[batchCount][];
            var next = -1;
            ApiResult<ChartInfo[]>? failure = null;

            // Workers claim ranges rather than allocating a scheduled task for every batch.
            async Task ReadBatchesAsync()
            {
                while (Volatile.Read(ref failure) is null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var index = Interlocked.Increment(ref next);
                    if (index >= batchCount)
                    {
                        return;
                    }
                    var start = index * size;
                    var batch = new Guid[Math.Min(size, ids.Count - start)];
                    ids.CopyTo(start, batch, 0, batch.Length);
                    var result = await ReadBatchAsync(batch, cancellationToken).ConfigureAwait(false);
                    if (!result.TryGetValue(out var items))
                    {
                        Interlocked.CompareExchange(ref failure, result, null);
                        return;
                    }
                    batches[index] = items;
                }
            }

            var workers = new Task[Math.Min(batchCount, concurrency)];
            for (var i = 0; i < workers.Length; i++)
            {
                workers[i] = ReadBatchesAsync();
            }
            await Task.WhenAll(workers).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (failure is not null)
            {
                return failure;
            }
            var combined = new List<ChartInfo>(ids.Count);
            foreach (var batch in batches)
            {
                combined.AddRange(batch);
            }
            return new ApiResult<ChartInfo[]>(combined.ToArray(), HttpStatusCode.OK);
        }

        /// <summary>Reads changes through the server's current time.</summary>
        /// <param name="from">Inclusive lower bound.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The change window, including its completeness flag and actual end time.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ChartChanges>> GetChangesAsync(DateTimeOffset from, CancellationToken cancellationToken = default)
        {
            return GetChangesAsync(from, null, cancellationToken);
        }

        /// <summary>Queries an inclusive-start, exclusive-end time range with UTC millisecond precision.</summary>
        /// <param name="from">Inclusive lower bound.</param>
        /// <param name="to">Exclusive upper bound, or null for server time.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The change window. An incomplete window requires a full catalog refresh.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ChartChanges>> GetChangesAsync(DateTimeOffset from, DateTimeOffset? to,
            CancellationToken cancellationToken = default)
        {
            const string Format = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
            var path = new QueryString("maichart/changes");
            path.Add("from", from.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture));
            path.Add("to", to?.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture));
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.ChartChanges, cancellationToken);
        }

        /// <summary>Deduplicates the full input before partitioning to keep the first request order.</summary>
        /// <param name="input">All chart identifiers.</param>
        /// <param name="token">Cancels the scan.</param>
        /// <returns>The distinct identifiers.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the scan.</exception>
        private static List<Guid> DistinctIds(IReadOnlyList<Guid> input, CancellationToken token)
        {
            var seen = new HashSet<Guid>();
            var ids = new List<Guid>(input.Count);
            for (var i = 0; i < input.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                var id = input[i];
                if (seen.Add(id))
                {
                    ids.Add(id);
                }
            }
            return ids;
        }

        /// <summary>Sends one read-only POST and verifies the membership of the returned chart entries.</summary>
        /// <param name="ids">The ordered distinct IDs of the batch.</param>
        /// <param name="token">Cancels the request.</param>
        /// <returns>The matching entries in request order or an error for unrecognized or repeated entries.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        private Task<ApiResult<ChartInfo[]>> ReadBatchAsync(Guid[] ids, CancellationToken token)
        {
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, "maichart/info", ApiJson.Content(ids, json.ChartIds));
            return _transport.SendAsync(request, (response, body) =>
            {
                ApiTransport.RequireStatus(response, HttpStatusCode.OK);
                var received = ApiJson.Read(body, json.ChartInfos);
                var byId = new Dictionary<Guid, ChartInfo>(received.Length);
                foreach (var info in received)
                {
                    if (info?.Metadata is null || !byId.TryAdd(info.Metadata.Id, info))
                    {
                        throw new JsonException("A chart entry is missing its identity or is duplicated.");
                    }
                }
                var position = 0;
                foreach (var id in ids)
                {
                    if (byId.TryGetValue(id, out var info))
                    {
                        received[position++] = info;
                    }
                }
                if (position != received.Length)
                {
                    throw new JsonException("The response contains an unrequested chart.");
                }
                return received;
            }, token, mayChangeState: false);
        }
    }
}
