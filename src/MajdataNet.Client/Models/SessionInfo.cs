using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a login session visible to the current user.</summary>
    public sealed class SessionInfo
    {
        /// <summary>Gets or sets the session identifier used to select a session for logout.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the numeric permission flags, retaining unknown bits.</summary>
        public ulong Permissions { get; set; }

        /// <summary>Gets or sets the effective group names, present only on the current-session endpoint.</summary>
        public string[] Groups { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the time the session was created.</summary>
        public DateTimeOffset GeneTime { get; set; }

        /// <summary>Gets or sets the session expiration time.</summary>
        public DateTimeOffset ExpiredTime { get; set; }

        /// <summary>Gets or sets the last activity time.</summary>
        public DateTimeOffset LastActiveTime { get; set; }

        /// <summary>Gets or sets the last address observed by the server.</summary>
        [JsonPropertyName("remoteIP")]
        public string? RemoteIp { get; set; }

        /// <summary>Gets or sets the optional address history on development servers.</summary>
        [JsonPropertyName("remoteIPHistory")]
        public string[]? RemoteIpHistory { get; set; }
    }
}
