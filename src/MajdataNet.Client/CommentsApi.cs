using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Reads and manages individual comments and account discussions.</summary>
    public sealed class CommentsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal CommentsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads a linked comment with its nested replies.</summary>
        /// <param name="commentId">The comment identifier.</param>
        /// <param name="sort">The order of replies.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The thread or a failure.</returns>
        /// <exception cref="ArgumentException">The identifier or sort is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<CommentThread>> GetThreadAsync(string commentId, CommentSort sort = CommentSort.Best,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(commentId, nameof(commentId));
            var path = new QueryString($"comment/{id}");
            path.Add("sort", ApiInput.CommentOrder(sort));
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.CommentThread, cancellationToken);
        }

        /// <summary>Changes the body of a comment owned by the current account.</summary>
        /// <param name="commentId">The comment identifier.</param>
        /// <param name="body">The replacement comment text.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The saved comment or a failure.</returns>
        /// <exception cref="ArgumentException">The identifier or body is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<Comment>> EditAsync(string commentId, string body,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(commentId, nameof(commentId));
            var update = new CommentRequest
            {
                Body = ApiInput.Text(body, nameof(body))
            };
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(ApiTransport.PatchMethod, $"comment/{id}", ApiJson.Content(update, json.CommentRequest));
            return _transport.SendJsonAsync(request, json.Comment, cancellationToken);
        }

        /// <summary>Deletes the account’s own comment or performs an authorized moderation removal.</summary>
        /// <param name="commentId">The comment identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The deletion result, including whether a placeholder remains.</returns>
        /// <exception cref="ArgumentException">The identifier is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<CommentDeletion>> DeleteAsync(string commentId,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(commentId, nameof(commentId));
            var request = _transport.Request(HttpMethod.Delete, $"comment/{id}");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.CommentDeletion, cancellationToken);
        }

        /// <summary>Sets or withdraws the account’s vote on a comment.</summary>
        /// <param name="commentId">The comment identifier.</param>
        /// <param name="value">One for up, negative one for down, or zero to withdraw.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The saved vote and score or a failure.</returns>
        /// <exception cref="ArgumentException">The identifier or vote is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<CommentVote>> SetVoteAsync(string commentId, int value,
            CancellationToken cancellationToken = default)
        {
            var id = ApiInput.Segment(commentId, nameof(commentId));
            if (value is < -1 or > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            var vote = new VoteRequest
            {
                Value = value
            };
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Put, $"comment/{id}/vote", ApiJson.Content(vote, json.VoteRequest));
            return _transport.SendJsonAsync(request, json.CommentVote, cancellationToken);
        }

        /// <summary>Lists an account’s visible comments without nested replies.</summary>
        /// <param name="username">The case-sensitive username.</param>
        /// <param name="sort">Newest first or highest score first.</param>
        /// <param name="page">The one-based page number from 1 through 10000.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>One page of comments or a failure.</returns>
        /// <exception cref="ArgumentException">The username is blank or a paging or sorting argument is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserComments>> ListByUserAsync(string username, CommentSort sort = CommentSort.New,
            int page = 1, CancellationToken cancellationToken = default)
        {
            if (sort is not (CommentSort.New or CommentSort.Top))
            {
                throw new ArgumentOutOfRangeException(nameof(sort));
            }
            if (page is < 1 or > 10000)
            {
                throw new ArgumentOutOfRangeException(nameof(page));
            }
            var path = new QueryString("account/comments");
            path.Add("username", ApiInput.Text(username, nameof(username)));
            path.Add("sort", ApiInput.CommentOrder(sort));
            path.Add("page", page);
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.UserComments, cancellationToken);
        }
    }
}
