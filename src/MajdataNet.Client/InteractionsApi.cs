using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Handles votes, discussion pages, counters and compatibility forms for charts.</summary>
    public sealed class InteractionsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal InteractionsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads current counters, including the session's vote.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The counters or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<InteractionSummary>> GetSummaryAsync(Guid chartId, CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync($"maichart/{chartId:D}/interactsum", ProtocolJsonContext.Default.InteractionSummary, cancellationToken);
        }

        /// <summary>Sets the account's absolute vote on a chart.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="value">One for up, negative one for down, or zero to withdraw.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The saved vote and updated counters, or a failure.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The vote is outside the allowed range.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<VoteResult>> SetVoteAsync(Guid chartId, int value, CancellationToken cancellationToken = default)
        {
            if (value is < -1 or > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            var vote = new VoteRequest
            {
                Value = value
            };
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Put, $"maichart/{chartId:D}/vote", ApiJson.Content(vote, json.VoteRequest));
            return _transport.SendJsonAsync(request, json.VoteResult, cancellationToken);
        }

        /// <summary>Reads a page of top-level comments and their replies.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="sort">The desired comment order.</param>
        /// <param name="page">A one-based page number up to 10000.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The page, including any nested replies.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The page or sort is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<CommentPage>> GetCommentsAsync(Guid chartId, CommentSort sort = CommentSort.Best, int page = 1,
            CancellationToken cancellationToken = default)
        {
            if (page is < 1 or > 10000)
            {
                throw new ArgumentOutOfRangeException(nameof(page));
            }
            var order = ApiInput.CommentOrder(sort);
            var path = new QueryString($"maichart/{chartId:D}/comments");
            path.Add("sort", order);
            path.Add("page", page);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.CommentPage, cancellationToken);
        }

        /// <summary>Posts one comment without automatic replay.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="body">The unescaped comment text.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The created comment or failure details, including any Retry-After header.</returns>
        /// <exception cref="ArgumentException">The body is blank.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Comment>> PostCommentAsync(Guid chartId, string body, CancellationToken cancellationToken = default)
        {
            return PostCommentAsync(chartId, body, null, cancellationToken);
        }

        /// <summary>Posts a comment or a reply exactly once per call.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="body">The unescaped comment text. The server normalizes and validates it.</param>
        /// <param name="parentId">The parent identifier, or null for a top-level comment.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The new comment and its location on 201, or a failure.</returns>
        /// <exception cref="ArgumentException">The body is blank.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Comment>> PostCommentAsync(Guid chartId, string body, string? parentId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                throw new ArgumentException("Comment text is required.", nameof(body));
            }
            var comment = new CommentRequest
            {
                Body = body,
                ParentId = parentId
            };
            var json = ProtocolJsonContext.Default;
            var content = ApiJson.Content(comment, json.CommentRequest);
            var request = _transport.Request(HttpMethod.Post, $"maichart/{chartId:D}/comments", content);
            return _transport.SendJsonAsync(request, json.Comment, cancellationToken, HttpStatusCode.Created);
        }

        /// <summary>Reads counters for multiple charts in a single read-only POST.</summary>
        /// <param name="chartIds">Chart identifiers in the desired order.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>One summary per found chart, omitting duplicates and unknown IDs.</returns>
        /// <exception cref="ArgumentNullException">The identifier array is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<InteractionSummary[]>> GetSummariesAsync(Guid[] chartIds,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(chartIds, nameof(chartIds));
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, "maichart/interactsum", ApiJson.Content(chartIds, json.ChartIds));
            return _transport.SendJsonAsync(request, json.InteractionSummaries, cancellationToken, mayChangeState: false);
        }

        /// <summary>Reads the game compatibility view of chart interactions.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The full legacy tree or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<LegacyInteraction>> GetLegacyAsync(Guid chartId,
            CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync($"maichart/{chartId:D}/interact", ProtocolJsonContext.Default.LegacyInteraction, cancellationToken);
        }

        /// <summary>Submits a vote or a comment using the game compatibility form.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="type">The interaction to change.</param>
        /// <param name="content">The required body for comments only.</param>
        /// <param name="replyTo">An optional parent identifier for replies.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The registration outcome without a response body.</returns>
        /// <exception cref="ArgumentException">The interaction type or its associated fields are invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> PostLegacyAsync(Guid chartId, InteractionType type, string? content = null,
            string? replyTo = null, CancellationToken cancellationToken = default)
        {
            var form = InteractionForm(type);
            if (type == InteractionType.Comment)
            {
                form.Add("content", ApiInput.Text(content, nameof(content)));
                if (replyTo is not null)
                {
                    form.Add("replyTo", ApiInput.Text(replyTo, nameof(replyTo)));
                }
            }
            else if (content is not null || replyTo is not null)
            {
                throw new ArgumentException("Only a comment can include content or a reply target.", nameof(type));
            }
            var request = _transport.Request(HttpMethod.Post, $"maichart/{chartId:D}/interact", new FormUrlEncodedContent(form));
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Withdraws a vote in the specified direction or deletes a legacy comment.</summary>
        /// <param name="chartId">The chart identifier.</param>
        /// <param name="type">The interaction to change.</param>
        /// <param name="commentId">The required identifier for comment deletion only.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The removal outcome.</returns>
        /// <exception cref="ArgumentException">The interaction type or comment identifier is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> DeleteLegacyAsync(Guid chartId, InteractionType type, string? commentId = null,
            CancellationToken cancellationToken = default)
        {
            var form = InteractionForm(type);
            if (type == InteractionType.Comment)
            {
                form.Add("comment-id", ApiInput.Text(commentId, nameof(commentId)));
            }
            else if (commentId is not null)
            {
                throw new ArgumentException("A vote has no comment identifier.", nameof(commentId));
            }
            var request = _transport.Request(HttpMethod.Delete, $"maichart/{chartId:D}/interact", new FormUrlEncodedContent(form));
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Starts a game compatibility form with the case-sensitive interaction name.</summary>
        /// <param name="type">The interaction kind.</param>
        /// <returns>A form with the type field populated.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The type is unknown.</exception>
        private static Dictionary<string, string> InteractionForm(InteractionType type)
        {
            return new Dictionary<string, string>
            {
                ["type"] = type switch
                {
                    InteractionType.Like => "like",
                    InteractionType.Dislike => "dislike",
                    InteractionType.Comment => "comment",
                    _ => throw new ArgumentOutOfRangeException(nameof(type))
                }
            };
        }
    }
}
