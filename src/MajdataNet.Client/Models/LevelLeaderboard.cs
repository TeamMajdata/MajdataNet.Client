using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The highest scores for one level hash.</summary>
    public sealed class LevelLeaderboard
    {
        /// <summary>Gets or sets the level hash.</summary>
        [JsonRequired]
        public string LevelHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the ordered score entries.</summary>
        [JsonRequired]
        public LeaderboardEntry[] Scores { get; set; } = Array.Empty<LeaderboardEntry>();
    }
}
