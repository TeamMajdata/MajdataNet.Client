using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A live comment in the game compatibility response.</summary>
    public sealed class LegacyComment
    {
        /// <summary>Gets or sets the comment identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the author username.</summary>
        public string Sender { get; set; } = string.Empty;

        /// <summary>Gets or sets the comment text.</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the creation time.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Gets or sets the visible nested replies.</summary>
        public LegacyComment[] Replies { get; set; } = Array.Empty<LegacyComment>();
    }
}
