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
    /// <summary>Reads leaderboards and submits a score once using an explicitly selected protocol.</summary>
    public sealed class ScoresApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal ScoresApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads the leaderboard lists for one chart.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>Scores indexed by difficulty and any available level hashes.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ChartLeaderboard>> GetLeaderboardAsync(Guid chartId, CancellationToken cancellationToken = default)
        {
            var path = $"maiscore/leaderboard/chart/by-id/{chartId:D}";
            return _transport.GetAsync(path, ProtocolJsonContext.Default.ChartLeaderboard, cancellationToken);
        }

        /// <summary>Submits a play by level hash. A lost response never triggers a retry or a legacy submission.</summary>
        /// <param name="levelHash">The played level's 64 lowercase hexadecimal characters.</param>
        /// <param name="score">The chart ID and result, without routing or legacy fields.</param>
        /// <param name="cancellationToken">Cancels the request, which may already have reached the service.</param>
        /// <returns>The submission outcome. HTTP 200 has no payload.</returns>
        /// <exception cref="ArgumentException">The level hash or score is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> SubmitAsync(string levelHash, ScoreRequest score, CancellationToken cancellationToken = default)
        {
            if (levelHash is not { Length: 64 })
            {
                throw new ArgumentException("A level hash must have 64 characters.", nameof(levelHash));
            }
            foreach (var character in levelHash)
            {
                if (character is not (>= '0' and <= '9' or >= 'a' and <= 'f'))
                {
                    throw new ArgumentException("A level hash must be lowercase hexadecimal.", nameof(levelHash));
                }
            }
            if (score is null)
            {
                throw new ArgumentNullException(nameof(score));
            }
            ValidateScore(score.Acc, score.DxScore);
            var content = ApiJson.Content(score, ProtocolJsonContext.Default.ScoreRequest);
            var request = _transport.Request(HttpMethod.Post, "maiscore/level/" + levelHash, content);
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Submits a play to the compatibility endpoint selected by the caller.</summary>
        /// <param name="chartId">The played chart.</param>
        /// <param name="score">The original chart hash, level index and result.</param>
        /// <param name="cancellationToken">Cancels the request, which may already have reached the service.</param>
        /// <returns>The submission outcome. A rejected chart hash is not retried.</returns>
        /// <exception cref="ArgumentException">The score, chart hash or difficulty index is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> SubmitLegacyAsync(Guid chartId, LegacyScoreRequest score, CancellationToken cancellationToken = default)
        {
            if (score is null)
            {
                throw new ArgumentNullException(nameof(score));
            }
            if (string.IsNullOrWhiteSpace(score.Hash) || score.ChartLevel is < 0 or > 6)
            {
                throw new ArgumentException("A chart hash and a level from 0 to 6 are required.", nameof(score));
            }
            ValidateScore(score.Acc, score.DxScore);
            var content = ApiJson.Content(score, ProtocolJsonContext.Default.LegacyScoreRequest);
            var request = _transport.Request(HttpMethod.Post, $"maichart/{chartId:D}/score", content);
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Checks the compatibility signals used by MajdataPlay without sending another play.</summary>
        /// <param name="result">The result of a level-hash submission.</param>
        /// <returns>True for HTTP 405, 501 or a 404 without a business code or with code 40499. A missing level is not a routing failure.</returns>
        /// <exception cref="ArgumentNullException">The result is null.</exception>
        public static bool IsLevelRouteUnsupported(ApiResult result)
        {
            if (result is null)
            {
                throw new ArgumentNullException(nameof(result));
            }
            return result.StatusCode is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented
                || (result.StatusCode == HttpStatusCode.NotFound && result.Error?.Code is null or ApiCodes.ApiNotSupported);
        }

        /// <summary>Checks the basic numeric constraints common to both submission bodies.</summary>
        /// <param name="accuracy">The DX and classic percentages.</param>
        /// <param name="dxScore">The nonnegative DX score.</param>
        /// <exception cref="ArgumentException">The accuracy is missing or the score is outside protocol bounds.</exception>
        private static void ValidateScore(Accuracy accuracy, long dxScore)
        {
            if (accuracy is null || accuracy.Dx is not (>= 0 and <= 101) || accuracy.Classic is not (>= 0 and <= 104) || dxScore < 0)
            {
                throw new ArgumentException("The score or accuracy is out of range.");
            }
        }
    }
}
