using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Manages group memberships as an administrator.</summary>
    public sealed class AdminGroupsApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal AdminGroupsApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Lists the user group names.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The group names in server order or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<string[]>> ListAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("admin/groups", ProtocolJsonContext.Default.Strings, cancellationToken);
        }

        /// <summary>Lists accounts with effective membership in a group.</summary>
        /// <param name="group">A group name returned by the service.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The accounts and their effective groups or a failure.</returns>
        /// <exception cref="ArgumentException">The group name is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserGroups[]>> ListMembersAsync(string group,
            CancellationToken cancellationToken = default)
        {
            var name = ApiInput.Segment(group, nameof(group));
            return _transport.GetAsync($"admin/groups/{name}/members", ProtocolJsonContext.Default.GroupMembers, cancellationToken);
        }

        /// <summary>Reads one account’s current group memberships.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The account and its effective groups or a failure.</returns>
        /// <exception cref="ArgumentException">The username is blank or a dot segment.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserGroups>> GetForUserAsync(string username,
            CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            return _transport.GetAsync($"admin/users/{user}/groups", ProtocolJsonContext.Default.UserGroups, cancellationToken);
        }

        /// <summary>Grants an account membership in a group.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="group">A group name returned by the service.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The resulting group memberships or a failure.</returns>
        /// <exception cref="ArgumentException">The username or group name is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserGroups>> AddMemberAsync(string username, string group,
            CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            var name = ApiInput.Segment(group, nameof(group));
            var request = _transport.Request(HttpMethod.Put, $"admin/users/{user}/groups/{name}");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.UserGroups, cancellationToken);
        }

        /// <summary>Removes an account from a group. Removing administrator membership also clears inherited groups.</summary>
        /// <param name="username">The target username.</param>
        /// <param name="group">A group name returned by the service.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The resulting group memberships or a failure.</returns>
        /// <exception cref="ArgumentException">The username or group name is invalid.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserGroups>> RemoveMemberAsync(string username, string group,
            CancellationToken cancellationToken = default)
        {
            var user = ApiInput.Segment(username, nameof(username));
            var name = ApiInput.Segment(group, nameof(group));
            var request = _transport.Request(HttpMethod.Delete, $"admin/users/{user}/groups/{name}");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.UserGroups, cancellationToken);
        }
    }
}
