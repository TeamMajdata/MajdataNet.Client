using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Administrative view of an account without its credential.</summary>
    public sealed class AdminUser
    {
        /// <summary>Gets or sets the account identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the account username.</summary>
        [JsonRequired]
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name.</summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>Gets or sets the email address if available.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the account introduction.</summary>
        public string? Introduction { get; set; }

        /// <summary>Gets or sets the current login state.</summary>
        [JsonRequired]
        public AccountState State { get; set; }

        /// <summary>Gets or sets the registration time.</summary>
        public DateTimeOffset JoinDate { get; set; }

        /// <summary>Gets or sets the current group names.</summary>
        [JsonRequired]
        public string[] Groups { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the ban details when recorded.</summary>
        public UserBan? Ban { get; set; }
    }
}
