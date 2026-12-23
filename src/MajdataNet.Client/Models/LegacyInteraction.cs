using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The chart interaction tree used by older game clients.</summary>
    public sealed class LegacyInteraction
    {
        /// <summary>Gets or sets whether the current account liked the chart.</summary>
        public bool IsLiked { get; set; }

        /// <summary>Gets or sets whether the current account disliked the chart.</summary>
        [JsonPropertyName("isDisLiked")]
        public bool IsDisliked { get; set; }

        /// <summary>Gets or sets the recorded play count.</summary>
        public int Plays { get; set; }

        /// <summary>Gets or sets the usernames of accounts that liked the chart.</summary>
        [JsonRequired]
        public string[] Likes { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the number of negative votes.</summary>
        [JsonPropertyName("disLikeCount")]
        public int DislikeCount { get; set; }

        /// <summary>Gets or sets the live discussion in posting order.</summary>
        [JsonRequired]
        public LegacyComment[] Comments { get; set; } = Array.Empty<LegacyComment>();
    }
}
