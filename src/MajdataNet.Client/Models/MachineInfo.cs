using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a registered cabinet or its registration response.</summary>
    public sealed class MachineInfo
    {
        /// <summary>Gets or sets the session identifier from registration. The machine identifier is a separate cookie.</summary>
        public string? Id { get; set; }

        /// <summary>Gets or sets the cabinet name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the cabinet description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the approximate location.</summary>
        public string? Place { get; set; }

        /// <summary>Gets or sets the network address observed by the service.</summary>
        [JsonPropertyName("remoteIP")]
        public string? RemoteIp { get; set; }
    }
}
