using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a profile with optional private and legacy fields.</summary>
    public sealed class UserProfile
    {
        /// <summary>Gets or sets the account identifier when available. A delegated profile can supply a placeholder.</summary>
        public string? Id { get; set; }

        /// <summary>Gets or sets the account name.</summary>
        [JsonRequired]
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the display nickname.</summary>
        public string? Nickname { get; set; }

        /// <summary>Gets or sets the user introduction.</summary>
        public string? Introduction { get; set; }

        /// <summary>Gets or sets the address when visible to the requesting account.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the avatar identifier.</summary>
        public string? AvatarId { get; set; }

        /// <summary>Gets or sets the account creation time.</summary>
        public DateTimeOffset JoinDate { get; set; }
    }
}
