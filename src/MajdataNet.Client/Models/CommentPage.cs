using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains one page of top-level comments with nested replies.</summary>
    public sealed class CommentPage
    {
        /// <summary>Gets or sets the comments on this page.</summary>
        [JsonRequired]
        public Comment[] Items { get; set; } = Array.Empty<Comment>();

        /// <summary>Gets or sets the total number of top-level entries including placeholders.</summary>
        public int Total { get; set; }

        /// <summary>Gets or sets the optional legacy count. Prefer the interaction summary for live counts.</summary>
        public int? CommentCount { get; set; }

        /// <summary>Gets or sets the one-based page number.</summary>
        public int Page { get; set; }

        /// <summary>Gets or sets the maximum number of top-level entries on this page.</summary>
        public int PageSize { get; set; }

        /// <summary>Gets or sets the order used by the service.</summary>
        public CommentSort Sort { get; set; }
    }
}
