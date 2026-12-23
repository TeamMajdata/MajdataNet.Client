using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>One account’s accumulated results over a time window.</summary>
    public sealed class PeriodRankingEntry
    {
        /// <summary>Gets or sets the account identifier.</summary>
        [JsonRequired]
        public string PlayerId { get; set; } = string.Empty;

        /// <summary>Gets or sets the public username.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the accumulated DX score.</summary>
        [JsonPropertyName("totalDXScore")]
        public long TotalDxScore { get; set; }

        /// <summary>Gets or sets the combined DX accuracy.</summary>
        [JsonPropertyName("totalAccDX")]
        public double TotalAccDx { get; set; }

        /// <summary>Gets or sets the combined classic accuracy.</summary>
        public double TotalAccClassic { get; set; }

        /// <summary>Gets or sets the current public profile if available.</summary>
        public UserBrief? Player { get; set; }
    }
}
