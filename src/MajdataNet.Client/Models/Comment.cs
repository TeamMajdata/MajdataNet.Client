using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Represents a posted comment, a reply or a moderated placeholder.</summary>
    public sealed class Comment
    {
        /// <summary>Gets or sets the comment identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the chart identifier when available.</summary>
        public Guid? ChartId { get; set; }

        /// <summary>Gets or sets the optional chart title.</summary>
        public string? ChartTitle { get; set; }

        /// <summary>Gets or sets the chart hash.</summary>
        public string ChartHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the parent identifier for a reply.</summary>
        public string? ParentId { get; set; }

        /// <summary>Gets or sets the number of ancestors.</summary>
        public int Depth { get; set; }

        /// <summary>Gets or sets the account identifier when visible.</summary>
        public string? AuthorId { get; set; }

        /// <summary>Gets or sets the public author name.</summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>Gets or sets the public profile when available.</summary>
        public UserBrief? AuthorProfile { get; set; }

        /// <summary>Gets or sets the displayed comment text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Gets or sets the creation time.</summary>
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>Gets or sets the last edit time.</summary>
        public DateTimeOffset? EditedAt { get; set; }

        /// <summary>Gets or sets whether the author deleted this entry.</summary>
        public bool Deleted { get; set; }

        /// <summary>Gets or sets whether the entry has been removed by moderation.</summary>
        public bool Removed { get; set; }

        /// <summary>Gets or sets the net vote score.</summary>
        public int Score { get; set; }

        /// <summary>Gets or sets the current account’s vote.</summary>
        public int MyVote { get; set; }

        /// <summary>Gets or sets the number of replies.</summary>
        public int ReplyCount { get; set; }

        /// <summary>Gets or sets nested replies, or an empty array when omitted.</summary>
        public Comment[] Replies { get; set; } = Array.Empty<Comment>();
    }
}
