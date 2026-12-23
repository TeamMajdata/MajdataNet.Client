using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>An unresolved chart ownership offer.</summary>
    public sealed class PendingTransfer
    {
        /// <summary>Gets or sets the unique invitation event identifier.</summary>
        [JsonRequired]
        public Guid EventId { get; set; }

        /// <summary>Gets or sets the recipient account identifier.</summary>
        [JsonRequired]
        public string RecipientId { get; set; } = string.Empty;

        /// <summary>Gets or sets the user profile, if still available.</summary>
        public UserBrief? User { get; set; }

        /// <summary>Gets or sets whether to credit the previous owner after transfer.</summary>
        [JsonRequired]
        public bool KeepOriginalOwnerAsCoauthor { get; set; }
    }
}
