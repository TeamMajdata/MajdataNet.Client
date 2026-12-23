using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Checks connectivity and reads the identity of the configured API deployment.</summary>
    public sealed class ServerApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal ServerApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Gets the server identifier and display name.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The identity or a failure, including 404 on older servers.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ServerInfo>> GetInfoAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("info", ProtocolJsonContext.Default.ServerInfo, cancellationToken);
        }

        /// <summary>Checks connectivity to the configured service.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The pong status or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> PingAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("Ping", ProtocolJsonContext.Default.ApiStatus, cancellationToken);
        }
    }
}
