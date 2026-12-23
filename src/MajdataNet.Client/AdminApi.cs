using MajdataNet.Client.Internal;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Groups the routes that require an administrator session under the admin prefix.</summary>
    public sealed class AdminApi
    {
        /// <summary>Gets the group membership operations.</summary>
        public AdminGroupsApi Groups { get; }

        /// <summary>Gets the account administration operations.</summary>
        public AdminUsersApi Users { get; }

        /// <summary>Gets the event review operations.</summary>
        public AdminApplicationsApi Applications { get; }

        /// <summary>Gets announcement and notification operations.</summary>
        public AdminMessagesApi Messages { get; }

        /// <summary>Creates the administrator groups using the same session as the rest of the client.</summary>
        /// <param name="transport">The current session.</param>
        internal AdminApi(ApiTransport transport)
        {
            Groups = new AdminGroupsApi(transport);
            Users = new AdminUsersApi(transport);
            Applications = new AdminApplicationsApi(transport);
            Messages = new AdminMessagesApi(transport);
        }
    }
}
