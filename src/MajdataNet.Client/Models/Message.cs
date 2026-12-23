using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A message as seen by the current account.</summary>
    public sealed class Message
    {
        /// <summary>Gets or sets the message identifier used for paging.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the delivery kind.</summary>
        [JsonRequired]
        public MessageKind Kind { get; set; }

        /// <summary>Gets or sets the sender account identifier.</summary>
        public string SenderId { get; set; } = string.Empty;

        /// <summary>Gets or sets the target account, or null for a broadcast.</summary>
        public string? RecipientId { get; set; }

        /// <summary>Gets or sets the message body.</summary>
        [JsonRequired]
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the creation time.</summary>
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>Gets or sets whether the current viewer has read the message.</summary>
        public bool IsRead { get; set; }

        /// <summary>Gets or sets the recipient receipt visible to a direct sender, or null if unavailable.</summary>
        public bool? IsReadByRecipient { get; set; }
    }
}
