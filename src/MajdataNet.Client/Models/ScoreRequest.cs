using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains exactly the JSON body of a level-hash submission. The level hash is a path segment.</summary>
    public sealed class ScoreRequest
    {
        /// <summary>Gets or sets the chart played.</summary>
        public Guid ChartId { get; set; }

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
