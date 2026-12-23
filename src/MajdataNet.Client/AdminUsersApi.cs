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
    /// <summary>Manages accounts and access as an administrator.</summary>
    public sealed class AdminUsersApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal AdminUsersApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Reads the administrative view of a user account.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The account details or a failure.</returns>
        /// <exception cref="ArgumentException">The username is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AdminUser>> GetAsync(string username, CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            return _transport.GetAsync($"admin/users/{user}", ProtocolJsonContext.Default.AdminUser, cancellationToken);
        }

        /// <summary>Creates a user account as an administrator.</summary>
        /// <param name="account">The account fields and service credential.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The account and its location on HTTP 201 or a failure.</returns>
        /// <exception cref="ArgumentException">The account or a required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AdminUser>> CreateAsync(AdminCreateUser account,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(account, nameof(account));
            ApiInput.Text(account.Username, nameof(account));
            ApiInput.Text(account.Email, nameof(account));
            ApiInput.Text(account.PasswordCredential, nameof(account));
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, "admin/users", ApiJson.Content(account, json.AdminCreateUser));
            return _transport.SendJsonAsync(request, json.AdminUser, cancellationToken, HttpStatusCode.Created);
        }

        /// <summary>Changes selected account fields. Replacing the password invalidates existing sessions.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="update">Only the fields to change.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The updated account or a failure.</returns>
        /// <exception cref="ArgumentException">The username is invalid or the update is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AdminUser>> UpdateAsync(string username, AdminUserUpdate update,
            CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            ApiInput.Required(update, nameof(update));
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(ApiTransport.PatchMethod, $"admin/users/{user}", ApiJson.Content(update, json.AdminUserUpdate));
            return _transport.SendJsonAsync(request, json.AdminUser, cancellationToken);
        }

        /// <summary>Suspends an account and invalidates its sessions.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="reason">Optional reason of up to 500 characters after trimming.</param>
        /// <param name="expiresAt">Optional end time. Omit for a permanent suspension.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The suspended account or a failure.</returns>
        /// <exception cref="ArgumentException">The username is invalid or the reason exceeds 500 characters.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AdminUser>> BanAsync(string username, string? reason = null,
            DateTimeOffset? expiresAt = null, CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            reason = reason?.Trim();
            if (reason?.Length > 500)
            {
                throw new ArgumentOutOfRangeException(nameof(reason));
            }
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Put, $"admin/users/{user}/ban");
            if (!string.IsNullOrEmpty(reason) || expiresAt.HasValue)
            {
                var ban = new BanRequest
                {
                    Reason = string.IsNullOrEmpty(reason) ? null : reason,
                    ExpiresAt = expiresAt is { } end ? ApiInput.Timestamp(end) : null
                };
                request.Content = ApiJson.Content(ban, json.BanRequest);
            }
            return _transport.SendJsonAsync(request, json.AdminUser, cancellationToken);
        }

        /// <summary>Lifts an account suspension.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The resulting account or a failure.</returns>
        /// <exception cref="ArgumentException">The username is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AdminUser>> UnbanAsync(string username, CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            var request = _transport.Request(HttpMethod.Delete, $"admin/users/{user}/ban");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.AdminUser, cancellationToken);
        }
    }
}
