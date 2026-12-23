using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A page of player totals ordered by cumulative DX accuracy.</summary>
    public sealed class ScoreTotals
    {
        /// <summary>Gets or sets the snapshot generation time.</summary>
        [JsonPropertyName("geneTime")]
        public DateTimeOffset GeneratedAt { get; set; }

        /// <summary>Gets or sets the page of player totals.</summary>
        [JsonRequired]
        public PlayerScoreTotal[] Players { get; set; } = Array.Empty<PlayerScoreTotal>();
    }
}
