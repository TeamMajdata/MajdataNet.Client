using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a best score or an individual play independently of the current chart catalog.</summary>
    public sealed class ScoreDetails
    {
        /// <summary>Gets or sets the score ID. For an individual play, use this ID to request its replay.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of the player.</summary>
        public string PlayerId { get; set; } = string.Empty;

        /// <summary>Gets or sets the level hash associated with the score.</summary>
        public string LevelHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the chart played, or the chart of the latest best-score submission.</summary>
        public Guid ChartId { get; set; }

        /// <summary>Gets or sets the recorded accuracies.</summary>
        public Accuracy Acc { get; set; } = new();

        /// <summary>Gets or sets the recorded DX score.</summary>
        [JsonPropertyName("dxScore")]
        public long DxScore { get; set; }

        /// <summary>Gets or sets the recorded combo grade.</summary>
        public ComboState ComboState { get; set; }

        /// <summary>Gets or sets the counts by note type and grade, or null for best scores or unreported counts.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JudgeDetail? Detail { get; set; }

        /// <summary>Gets or sets the judgment style, or null for best scores or an unreported style.</summary>
        [JsonPropertyName("judge_style")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JudgeStyle? JudgeStyle { get; set; }

        /// <summary>Gets or sets the time of the play or the latest best-score submission.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Gets or sets the User-Agent of the play or latest best-score improvement, if known.</summary>
        public string? UserAgent { get; set; }

        /// <summary>Gets or sets whether this play has a replay, or null for a best score or an older server.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? HasRecord { get; set; }

        /// <summary>Gets or sets the ordered best-score changes, or null for an individual play.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ScoreModification[]? Modifications { get; set; }
    }
}
