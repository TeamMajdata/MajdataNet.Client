using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Holds leaderboards for the levels of a chart.</summary>
    public sealed class ChartLeaderboard
    {
        /// <summary>Gets or sets the Base64 chart hash.</summary>
        public string Hash { get; set; } = string.Empty;

        /// <summary>Gets or sets the seven nullable level hashes, or an empty array on older servers.</summary>
        public string?[] LevelHashes { get; set; } = Array.Empty<string?>();

        /// <summary>Gets or sets score lists by level, including the extra empty eighth slot on current servers.</summary>
        [JsonRequired]
        public LeaderboardEntry[][] Scores { get; set; } = Array.Empty<LeaderboardEntry[]>();
    }
}
