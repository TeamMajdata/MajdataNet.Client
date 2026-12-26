using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes one recorded input with exactly one timestamp in its original unit.</summary>
    public sealed class ReplayEvent
    {
        /// <summary>Gets or sets the format version, up to 127 for current events or 255 for legacy events.</summary>
        [JsonRequired]
        public byte Version { get; set; }

        /// <summary>Gets or sets the sensor number (0 through 127) or button number (128 through 255).</summary>
        [JsonRequired]
        public byte InputId { get; set; }

        /// <summary>Gets or sets the input state, 0 or 1 for current events or a full byte for legacy events.</summary>
        [JsonRequired]
        public byte State { get; set; }

        /// <summary>Gets or sets the signed time in milliseconds for a six-byte event, otherwise null.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? TimestampMs { get; set; }

        /// <summary>Gets or sets the signed time in 100-nanosecond ticks for an eleven-byte event, otherwise null.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? TimestampTicks { get; set; }
    }
}
