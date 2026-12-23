#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes an API deployment independently of its public address.</summary>
    public sealed class ServerInfo
    {
        /// <summary>Gets or sets the deployment identifier, which can be empty.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name configured on the server.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
