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
    }
}
