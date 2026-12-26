using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains the input recording of a single play.</summary>
    public sealed class PlayRecord
    {
        /// <summary>Gets or sets the individual score identifier used to request this recording (<c>play_record_id</c>).</summary>
        [JsonRequired]
        [JsonPropertyName("play_record_id")]
        public string PlayRecordId { get; set; } = string.Empty;

        /// <summary>Gets or sets the input events in their original submission order.</summary>
        [JsonRequired]
        public ReplayEvent[] Records { get; set; } = Array.Empty<ReplayEvent>();

        /// <summary>Gets the packed bytes per event, 6 for milliseconds or 11 for legacy ticks.</summary>
        /// <remarks>Inferred from the timestamps when a proxy omits the X-Record-Size header.</remarks>
        [JsonIgnore]
        public int RecordSize { get; internal set; }
    }
}
