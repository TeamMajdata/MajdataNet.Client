using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes one best score and its representative chart difficulty.</summary>
    public sealed class AccountScore
    {
        /// <summary>Gets or sets the stable best-score identifier, or an empty string from an older server.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the ordered plays that established or improved best values.</summary>
        public ScoreModification[] Modifications { get; set; } = Array.Empty<ScoreModification>();

        /// <summary>Gets or sets the best accuracies.</summary>
        public Accuracy Acc { get; set; } = new();

        /// <summary>Gets or sets the best DX score.</summary>
        [JsonPropertyName("dxScore")]
        public long DxScore { get; set; }

        /// <summary>Gets or sets the best combo grade.</summary>
        public ComboState ComboState { get; set; }

        /// <summary>Gets or sets the zero-based representative difficulty.</summary>
        public int ChartLevel { get; set; }

        /// <summary>Gets or sets the Base64 chart hash.</summary>
        public string Hash { get; set; } = string.Empty;

        /// <summary>Gets or sets the level identity, if the server supplies one.</summary>
        public string? LevelHash { get; set; }

        /// <summary>Gets or sets the representative chart.</summary>
        public Chart? ChartInfo { get; set; }

        /// <summary>Gets or sets the time of the latest submission.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Gets or sets the User-Agent of the last play to set a personal best in any metric, if known.</summary>
        public string? UserAgent { get; set; }
    }
}
