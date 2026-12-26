using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies a play by chart hash and difficulty when using the older submission endpoint.</summary>
    public sealed class LegacyScoreRequest
    {
        /// <summary>Gets or sets the Base64 hash of the chart text.</summary>
        public string Hash { get; set; } = string.Empty;

        /// <summary>Gets or sets the difficulty index from zero through six.</summary>
        public int ChartLevel { get; set; }

        /// <summary>Gets or sets the two accuracy values.</summary>
        public Accuracy Acc { get; set; } = new();

        /// <summary>Gets or sets the nonnegative DX score.</summary>
        [JsonPropertyName("dxScore")]
        public long DxScore { get; set; }

        /// <summary>Gets or sets the combo grade.</summary>
        public ComboState ComboState { get; set; }

        /// <summary>Gets or sets the counts by note type and grade, or null to omit them.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JudgeDetail? Detail { get; set; }

        /// <summary>Gets or sets the judgment style, or null to omit it. The default style is sent as zero.</summary>
        [JsonPropertyName("judge_style")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JudgeStyle? JudgeStyle { get; set; }

        /// <summary>Gets or sets optional input events in occurrence order, or null to omit the recording.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GameIORecord[]? Records { get; set; }
    }
}
