using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>An account and its effective user groups.</summary>
    public sealed class UserGroups
    {
        /// <summary>Gets or sets the account identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the account username.</summary>
        [JsonRequired]
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the current group names.</summary>
        [JsonRequired]
        public string[] Groups { get; set; } = Array.Empty<string>();
    }
}
