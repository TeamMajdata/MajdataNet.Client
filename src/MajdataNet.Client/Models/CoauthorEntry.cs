using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>One invitation or accepted chart credit.</summary>
    public sealed class CoauthorEntry
    {
        /// <summary>Gets or sets the unique invitation event identifier.</summary>
        [JsonRequired]
        public Guid EventId { get; set; }

        /// <summary>Gets or sets the invited account identifier.</summary>
        [JsonRequired]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the current attribution state.</summary>
        [JsonRequired]
        public CoauthorStatus Status { get; set; }

        /// <summary>Gets or sets the user profile, if still available.</summary>
        public UserBrief? User { get; set; }
    }
}
