using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The active or recorded suspension of an account.</summary>
    public sealed class UserBan
    {
        /// <summary>Gets or sets the optional reason.</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets the time the ban was applied.</summary>
        public DateTimeOffset BannedAt { get; set; }

        /// <summary>Gets or sets the expiration time, or null for a permanent ban.</summary>
        public DateTimeOffset? ExpiresAt { get; set; }

        /// <summary>Gets or sets the administrator account identifier.</summary>
        public string BannedBy { get; set; } = string.Empty;
    }
}
