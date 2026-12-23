using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Registers a cabinet and manages a single-use authorization request.</summary>
    public sealed class MachineApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal MachineApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Registers a cabinet under the host application's user agent.</summary>
        /// <param name="name">The cabinet display name.</param>
        /// <param name="description">An optional description shown to the approving user.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The registration result. The machine session and machine ID are stored by the cookie handler.</returns>
        /// <exception cref="ArgumentException">The cabinet name is empty.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<MachineInfo>> RegisterAsync(string name, string? description = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A cabinet name is required.", nameof(name));
            }
            var registration = new MachineRegistration
            {
                Name = name,
                Description = description
            };
            var json = ProtocolJsonContext.Default;
            var request = _transport.Request(HttpMethod.Post, "machine/register", ApiJson.Content(registration, json.MachineRegistration));
            return _transport.SendJsonAsync(request, json.MachineInfo, cancellationToken);
        }

        /// <summary>Reads the current cabinet identified by the machine session cookie.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The cabinet description or an error, including 404 if no registration is found.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<MachineInfo>> GetInfoAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("machine/info", ProtocolJsonContext.Default.MachineInfo, cancellationToken);
        }

        /// <summary>Reads a cabinet by its machine identifier.</summary>
        /// <param name="machineId">The machine ID, distinct from a registration's session ID.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The cabinet description or a failure.</returns>
        /// <exception cref="ArgumentException">The machine identifier is empty.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<MachineInfo>> GetInfoAsync(string machineId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(machineId))
            {
                throw new ArgumentException("A machine ID is required.", nameof(machineId));
            }
            var path = "machine/info?machine-id=" + Uri.EscapeDataString(machineId);
            return _transport.GetAsync(path, ProtocolJsonContext.Default.MachineInfo, cancellationToken);
        }

        /// <summary>Opens one authorization request for the registered cabinet.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The opaque request ID and the server-provided QR address in <see cref="ApiResult.Location"/>.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AuthorizationRequest>> RequestAuthorizationAsync(CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Post, "machine/auth/request");
            return _transport.SendAsync(request, static (response, body) =>
            {
                ApiTransport.RequireStatus(response, HttpStatusCode.Created);
                var authorization = ApiJson.Read(body, ProtocolJsonContext.Default.AuthorizationRequest);
                if (string.IsNullOrWhiteSpace(authorization.RequestId) || response.Headers.Location is null)
                {
                    throw new JsonException("Missing authorization ID or location.");
                }
                return authorization;
            }, cancellationToken);
        }

        /// <summary>Polls once for authorization. An approved request can only be collected once.</summary>
        /// <param name="requestId">The original unescaped authorization request identifier.</param>
        /// <param name="cancellationToken">Cancels this poll.</param>
        /// <returns>A pending value on 202, a grant on 200, or an error if the request is unavailable.</returns>
        /// <exception cref="ArgumentException">The request ID is empty.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AuthorizationCheck>> CheckAuthorizationAsync(string requestId, CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Get, AuthorizationPath("check", requestId));
            return _transport.SendAsync(request, static (response, body) =>
            {
                if (response.StatusCode == HttpStatusCode.Accepted)
                {
                    return new AuthorizationCheck
                    {
                        IsPending = true
                    };
                }
                ApiTransport.RequireStatus(response, HttpStatusCode.OK);
                var grant = ApiJson.Read(body, ProtocolJsonContext.Default.AuthorizationCheck);
                if (grant.Token is null || grant.UserInfo is null)
                {
                    throw new JsonException("Incomplete authorization grant.");
                }
                return grant;
            }, cancellationToken, mayChangeState: true);
        }

        /// <summary>Withdraws a pending authorization request.</summary>
        /// <param name="requestId">The original unescaped authorization request identifier.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The outcome, including 404 if already consumed or expired.</returns>
        /// <exception cref="ArgumentException">The request ID is empty.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> RevokeAuthorizationAsync(string requestId, CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Post, AuthorizationPath("revoke", requestId));
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Unregisters the current cabinet and ends its delegated session.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The result of the removal.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> UnregisterAsync(CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Post, "machine/unregister");
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Reads the cabinet that would receive a pending grant.</summary>
        /// <param name="requestId">The unescaped authorization identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The grantee type and cabinet details.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<MachineAuthorizationInfo>> GetAuthorizationInfoAsync(string requestId,
            CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync(AuthorizationPath("info", requestId), ProtocolJsonContext.Default.MachineAuthorizationInfo, cancellationToken);
        }

        /// <summary>Approves a cabinet authorization on behalf of the current signed-in account.</summary>
        /// <param name="requestId">The authorization identifier after user confirmation.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>HTTP 200 for a new grant or 204 if the request was not newly granted.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> PermitAuthorizationAsync(string requestId, CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Post, AuthorizationPath("permit", requestId));
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken, HttpStatusCode.NoContent);
        }

        /// <summary>Builds an authorization operation path.</summary>
        /// <param name="operation">The fixed action name.</param>
        /// <param name="requestId">The opaque request identifier.</param>
        /// <returns>The relative path with a single encoded query parameter.</returns>
        /// <exception cref="ArgumentException">The request ID is empty.</exception>
        private static string AuthorizationPath(string operation, string requestId)
        {
            if (string.IsNullOrWhiteSpace(requestId))
            {
                throw new ArgumentException("An authorization request ID is required.", nameof(requestId));
            }
            return "machine/auth/" + operation + "?auth-id=" + Uri.EscapeDataString(requestId);
        }
    }
}
