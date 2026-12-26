using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Reads scores, leaderboards and replays, and submits plays using the selected protocol.</summary>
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

        /// <summary>Reads the leaderboard shared by charts with the same level hash.</summary>
        /// <param name="levelHash">A 64-character lowercase hexadecimal level hash.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The highest scores for this difficulty or an error.</returns>
        /// <exception cref="ArgumentException">The hash is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<LevelLeaderboard>> GetLevelLeaderboardAsync(string levelHash,
            CancellationToken cancellationToken = default)
        {
            ValidateLevelHash(levelHash);
            var path = "maiscore/leaderboard/chart/by-level/" + levelHash;
            return _transport.GetAsync(path, ProtocolJsonContext.Default.LevelLeaderboard, cancellationToken);
        }

        /// <summary>Ranks accounts across specific charts and an inclusive time interval.</summary>
        /// <param name="query">Chart selection, interval, sort and aggregation.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The ranking in descending service order or an error.</returns>
        /// <exception cref="ArgumentException">The query, chart selection, time range or mode is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<PeriodRankingEntry[]>> GetPeriodLeaderboardAsync(PeriodLeaderboardQuery query,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(query, nameof(query));
            if (query.SongIds is not { Length: > 0 } || query.EndTime <= query.StartTime)
            {
                throw new ArgumentException("Supply one or more chart IDs and an increasing time range.", nameof(query));
            }
            if (query.SortBy is not (PeriodSort.DxAccuracy or PeriodSort.ClassicAccuracy or PeriodSort.DxScore)
                || query.ScoreType is not (PeriodScoreType.Total or PeriodScoreType.Best))
            {
                throw new ArgumentOutOfRangeException(nameof(query));
            }
            var json = ProtocolJsonContext.Default;
            var content = ApiJson.Content(query, json.PeriodLeaderboardQuery);
            var request = _transport.Request(HttpMethod.Post, "maiscore/leaderboard/period", content);
            return _transport.SendJsonAsync(request, json.PeriodRankingEntries, cancellationToken, mayChangeState: false);
        }

        /// <summary>Reads a best score or individual play by its score document identifier.</summary>
        /// <param name="scoreId">A 24-character hexadecimal best-score or individual-play identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The score details, or an error when the identifier is unknown. Raw IO events are not returned.</returns>
        /// <exception cref="ArgumentException">The score identifier is not 24 hexadecimal characters.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the operation.</exception>
        public Task<ApiResult<ScoreDetails>> GetDetailsAsync(string scoreId, CancellationToken cancellationToken = default)
        {
            ValidateScoreId(scoreId);
            return _transport.GetAsync("maiscore/by-id/" + scoreId, ProtocolJsonContext.Default.ScoreDetails, cancellationToken);
        }

        /// <summary>Reads the recorded inputs for one individual play.</summary>
        /// <param name="scoreId">The 24-character hexadecimal play ID, for example <see cref="ScoreModification.PlayRecordId"/>.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The replay in submission order. A best-score ID or a play without a recording returns HTTP 404.</returns>
        /// <exception cref="ArgumentException">The score identifier is not 24 hexadecimal characters.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the operation.</exception>
        public Task<ApiResult<PlayRecord>> GetRecordAsync(string scoreId, CancellationToken cancellationToken = default)
        {
            ValidateScoreId(scoreId);
            var path = "maiscore/" + ApiInput.Segment(scoreId, nameof(scoreId)) + "/record";
            var request = _transport.Request(HttpMethod.Get, path);
            return _transport.SendAsync(request, (response, bytes) =>
            {
                ApiTransport.RequireStatus(response, HttpStatusCode.OK);
                var replay = ApiJson.Read(bytes, ProtocolJsonContext.Default.PlayRecord);
                if (!string.Equals(replay.PlayRecordId, scoreId, StringComparison.OrdinalIgnoreCase) || replay.Records.Length == 0)
                {
                    throw new JsonException("Expected a recording for the requested play.");
                }

                var legacy = replay.Records[0]?.TimestampTicks is not null;
                replay.RecordSize = legacy ? 11 : 6;
                if (response.Headers.TryGetValues("X-Record-Size", out var sizes)
                    && !sizes.SequenceEqual(new[] { replay.RecordSize.ToString(CultureInfo.InvariantCulture) }))
                {
                    throw new JsonException("The replay size header disagrees with the event format.");
                }
                foreach (var input in replay.Records)
                {
                    var valid = legacy
                        ? input is { TimestampTicks: not null, TimestampMs: null }
                        : input is { TimestampMs: not null, TimestampTicks: null, Version: <= 127, State: <= 1 };
                    if (!valid)
                    {
                        throw new JsonException("Invalid or mixed replay events.");
                    }
                }
                return replay;
            }, cancellationToken);
        }

        /// <summary>Submits a play by level hash without returning the server-assigned identifiers.</summary>
        /// <param name="levelHash">The played level's 64 lowercase hexadecimal characters.</param>
        /// <param name="score">The chart ID and result, including optional judgments and IO events, without routing or legacy fields.</param>
        /// <param name="cancellationToken">Cancels the request, which may already have reached the service.</param>
        /// <returns>The submission outcome without the response identifiers. A lost response never triggers a retry or legacy submission.</returns>
        /// <exception cref="ArgumentException">The level hash or score is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> SubmitAsync(string levelHash, ScoreRequest score, CancellationToken cancellationToken = default)
        {
            var request = CreateLevelScoreRequest(levelHash, score);
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Submits a play by level hash and reads the identifiers assigned to the best score and this play.</summary>
        /// <param name="levelHash">The played level's 64 lowercase hexadecimal characters.</param>
        /// <param name="score">The chart ID and result, including optional judgments and IO events, without routing or legacy fields.</param>
        /// <param name="cancellationToken">Cancels the request, which may already have reached the service.</param>
        /// <returns>The submission identifiers or an error. A lost or invalid response can leave the outcome unknown and never triggers another submission.</returns>
        /// <exception cref="ArgumentException">The level hash or score is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ScoreSubmissionResult>> SubmitWithResultAsync(string levelHash, ScoreRequest score,
            CancellationToken cancellationToken = default)
        {
            var request = CreateLevelScoreRequest(levelHash, score);
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.ScoreSubmissionResult, cancellationToken);
        }

        /// <summary>Submits a play to the compatibility endpoint selected by the caller.</summary>
        /// <param name="chartId">The played chart.</param>
        /// <param name="score">The original chart hash, level index and result, including optional judgments and IO events.</param>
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
            ValidateScore(score.Acc, score.DxScore, score.Detail, score.JudgeStyle);
            ValidateRecords(score.Records, nameof(score));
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
                || (result.StatusCode == HttpStatusCode.NotFound && result.Error?.Code is null or ApiReturnCode.ApiNotSupported);
        }

        /// <summary>Checks the basic numeric constraints common to both submission bodies.</summary>
        /// <param name="accuracy">The DX and classic percentages.</param>
        /// <param name="dxScore">The nonnegative DX score.</param>
        /// <param name="detail">Optional judgment counts for the five note types.</param>
        /// <param name="judgeStyle">The reported judgment style, if any.</param>
        /// <exception cref="ArgumentException">The result or its judgments are outside protocol bounds.</exception>
        private static void ValidateScore(Accuracy accuracy, long dxScore, JudgeDetail? detail, JudgeStyle? judgeStyle)
        {
            if (accuracy is null || accuracy.Dx is not (>= 0 and <= 101) || accuracy.Classic is not (>= 0 and <= 104) || dxScore < 0)
            {
                throw new ArgumentException("The score or accuracy is out of range.");
            }
            if (judgeStyle is < JudgeStyle.Default or > JudgeStyle.Gori)
            {
                throw new ArgumentException("The judgment style must be between 0 and 3.", nameof(judgeStyle));
            }
            if (detail is not null && (!HasValidCounts(detail.Tap) || !HasValidCounts(detail.Hold)
                || !HasValidCounts(detail.Slide) || !HasValidCounts(detail.Break) || !HasValidCounts(detail.Touch)))
            {
                throw new ArgumentException("Each note type needs nonnegative judgment counts.", nameof(detail));
            }
        }

        /// <summary>Checks one note type before serializing a score.</summary>
        /// <param name="counts">The individual grade counts for the note type.</param>
        /// <returns>True when the group is present and every count is nonnegative.</returns>
        private static bool HasValidCounts(JudgeInfo? counts)
        {
            return counts is not null
                && counts.Miss >= 0 && counts.LateGood >= 0
                && counts.LateGreat3rd >= 0 && counts.LateGreat2nd >= 0 && counts.LateGreat >= 0
                && counts.LatePerfect3rd >= 0 && counts.LatePerfect2nd >= 0 && counts.Perfect >= 0
                && counts.FastPerfect2nd >= 0 && counts.FastPerfect3rd >= 0
                && counts.FastGreat >= 0 && counts.FastGreat2nd >= 0 && counts.FastGreat3rd >= 0
                && counts.FastGood >= 0 && counts.TooFast >= 0;
        }

        /// <summary>Validates and serializes a play for the level-hash submission route.</summary>
        /// <param name="levelHash">The played level's 64 lowercase hexadecimal characters.</param>
        /// <param name="score">The chart ID and result, including optional judgments and IO events.</param>
        /// <returns>The request ready to send to the service.</returns>
        /// <exception cref="ArgumentException">The level hash, score or IO events are invalid.</exception>
        private HttpRequestMessage CreateLevelScoreRequest(string levelHash, ScoreRequest score)
        {
            ValidateLevelHash(levelHash);
            if (score is null)
            {
                throw new ArgumentNullException(nameof(score));
            }
            ValidateScore(score.Acc, score.DxScore, score.Detail, score.JudgeStyle);
            ValidateRecords(score.Records, nameof(score));
            var content = ApiJson.Content(score, ProtocolJsonContext.Default.ScoreRequest);
            return _transport.Request(HttpMethod.Post, "maiscore/level/" + levelHash, content);
        }

        /// <summary>Validates optional game input events before serialization.</summary>
        /// <param name="records">The events in occurrence order, or null when omitted.</param>
        /// <param name="name">The public argument containing the events.</param>
        /// <exception cref="ArgumentException">The array is too long or an event is missing or outside protocol bounds.</exception>
        private static void ValidateRecords(GameIORecord[]? records, string name)
        {
            if (records is null)
            {
                return;
            }
            if (records.Length > GameIORecord.MaxRecordsPerPlay)
            {
                throw new ArgumentException("A score can include at most 174762 IO records.", name);
            }
            foreach (var record in records)
            {
                if (record is null || record.Version > 127 || record.State > 1)
                {
                    throw new ArgumentException("Each IO record needs a version from 0 through 127 and a state of 0 or 1.", name);
                }
            }
        }

        /// <summary>Validates the hexadecimal document identifier used by score lookup.</summary>
        /// <param name="scoreId">The unescaped identifier.</param>
        /// <exception cref="ArgumentException">The identifier is not exactly 24 hexadecimal characters.</exception>
        private static void ValidateScoreId(string scoreId)
        {
            if (scoreId is not { Length: 24 })
            {
                throw new ArgumentException("A score ID must have 24 hexadecimal characters.", nameof(scoreId));
            }
            foreach (var character in scoreId)
            {
                if (character is not (>= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F'))
                {
                    throw new ArgumentException("A score ID must be hexadecimal.", nameof(scoreId));
                }
            }
        }

        /// <summary>Validates the shared level identifier used for scores and rankings.</summary>
        /// <param name="levelHash">The unescaped hash.</param>
        /// <exception cref="ArgumentException">The hash is not a lowercase hexadecimal level identifier.</exception>
        private static void ValidateLevelHash(string levelHash)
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
        }
    }
}
