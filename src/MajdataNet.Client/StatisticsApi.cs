using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Queries score totals, player ratings and play history.</summary>
    public sealed class StatisticsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal StatisticsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads per-player totals across all levels.</summary>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A page of totals or an error.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ScoreTotals>> GetTotalsAsync(int page = 0, int pageSize = 30,
            CancellationToken cancellationToken = default)
        {
            return ReadTotalsAsync("maiscore/sum/all", page, pageSize, cancellationToken);
        }

        /// <summary>Reads per-player totals across charts uploaded or coauthored by the account.</summary>
        /// <param name="username">The account username.</param>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A page of totals or an error.</returns>
        /// <exception cref="ArgumentException">The identifier or paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ScoreTotals>> GetAuthorTotalsAsync(string username, int page = 0, int pageSize = 30,
            CancellationToken cancellationToken = default)
        {
            var segment = ApiInput.Segment(username, nameof(username));
            return ReadTotalsAsync($"maiscore/sum/chart/by-author/{segment}", page, pageSize, cancellationToken);
        }

        /// <summary>Reads per-player totals across charts uploaded by the account.</summary>
        /// <param name="uploader">The uploader username.</param>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A page of totals or an error.</returns>
        /// <exception cref="ArgumentException">The identifier or paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ScoreTotals>> GetUploaderTotalsAsync(string uploader, int page = 0, int pageSize = 30,
            CancellationToken cancellationToken = default)
        {
            var segment = ApiInput.Segment(uploader, nameof(uploader));
            return ReadTotalsAsync($"maiscore/sum/chart/by-uploader/{segment}", page, pageSize, cancellationToken);
        }

        /// <summary>Reads per-player totals across all difficulties of a chart.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A page of totals or an error.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ScoreTotals>> GetChartTotalsAsync(Guid chartId, int page = 0, int pageSize = 30,
            CancellationToken cancellationToken = default)
        {
            return ReadTotalsAsync($"maiscore/sum/chart/by-id/{chartId:D}", page, pageSize, cancellationToken);
        }

        /// <summary>Reads per-player totals across charts matching the original chart hash.</summary>
        /// <param name="hash">The unescaped Base64 chart hash.</param>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A page of totals or an error.</returns>
        /// <exception cref="ArgumentException">The identifier or paging parameters are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ScoreTotals>> GetChartTotalsByHashAsync(string hash, int page = 0, int pageSize = 30,
            CancellationToken cancellationToken = default)
        {
            var segment = ApiInput.Segment(hash, nameof(hash));
            return ReadTotalsAsync($"maiscore/sum/chart/by-hash/{segment}", page, pageSize, cancellationToken);
        }

        /// <summary>Reads a single account’s all-time score total.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The account statistics or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<PlayerScoreTotal>> GetPlayerTotalAsync(string userId,
            CancellationToken cancellationToken = default)
        {
            var key = ApiInput.Segment(userId, nameof(userId));
            return _transport.GetAsync($"maiscore/sum/user/by-id/{key}", ProtocolJsonContext.Default.PlayerScoreTotal, cancellationToken);
        }

        /// <summary>Reads a single account’s all-time score total.</summary>
        /// <param name="username">The account username.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The account statistics or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<PlayerScoreTotal>> GetPlayerTotalByUsernameAsync(string username,
            CancellationToken cancellationToken = default)
        {
            var key = ApiInput.Segment(username, nameof(username));
            return _transport.GetAsync($"maiscore/sum/user/by-username/{key}", ProtocolJsonContext.Default.PlayerScoreTotal, cancellationToken);
        }

        /// <summary>Reads a player’s rating and best scores.</summary>
        /// <param name="username">The account username.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The account statistics or an error.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<PlayerRating>> GetRatingAsync(string username,
            CancellationToken cancellationToken = default)
        {
            var key = ApiInput.Segment(username, nameof(username));
            return _transport.GetAsync($"maiscore/rating/by-username/{key}", ProtocolJsonContext.Default.PlayerRating, cancellationToken);
        }

        /// <summary>Reads the lifetime play count and a sparse series of UTC daily counts.</summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="days">How many days to include, from 1 through 3650.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The heatmap or an error.</returns>
        /// <exception cref="ArgumentException">The account identifier or number of days is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<PlayHeatmap>> GetHeatmapAsync(string userId, int days = 365,
            CancellationToken cancellationToken = default)
        {
            if (days is < 1 or > 3650)
            {
                throw new ArgumentOutOfRangeException(nameof(days));
            }
            var path = new QueryString("maiscore/history/heatmap");
            path.Add("userId", ApiInput.Text(userId, nameof(userId)));
            path.Add("days", days);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.PlayHeatmap, cancellationToken);
        }

        /// <summary>Applies the shared paging contract to the selected score population.</summary>
        /// <param name="route">The relative route with any encoded identifier.</param>
        /// <param name="page">The zero-based page number.</param>
        /// <param name="pageSize">The requested number of accounts.</param>
        /// <param name="token">Cancels the request.</param>
        /// <returns>The requested page or a failure.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The paging arguments are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        private Task<ApiResult<ScoreTotals>> ReadTotalsAsync(string route, int page, int pageSize, CancellationToken token)
        {
            var path = new QueryString(route);
            path.AddPage(page, pageSize);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.ScoreTotals, token);
        }
    }
}
