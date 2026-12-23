using MajdataNet.Client.Internal;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Groups the routes that require an administrator session under the admin prefix.</summary>
    public sealed class AdminApi
    {
        /// <summary>Gets the event review operations.</summary>
        public AdminApplicationsApi Applications { get; }

        /// <summary>Creates the administrator groups using the same session as the rest of the client.</summary>
        /// <param name="transport">The current session.</param>
        internal AdminApi(ApiTransport transport)
        {
            Applications = new AdminApplicationsApi(transport);
        }
    }
}
