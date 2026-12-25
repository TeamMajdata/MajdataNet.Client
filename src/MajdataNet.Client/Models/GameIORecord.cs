#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes one input event submitted with a play, in occurrence order.</summary>
    public sealed class GameIORecord
    {
        /// <summary>The maximum number of events that fit in one mebibyte of packed data.</summary>
        public const int MaxRecordsPerPlay = 174762;

        /// <summary>Gets or sets the wire format version from 0 through 127.</summary>
        public byte Version { get; set; }

        /// <summary>Gets or sets the combined input number, with sensors from 0 through 127 and buttons from 128 through 255.</summary>
        public byte InputId { get; set; }

        /// <summary>Gets or sets the input state, either 0 or 1.</summary>
        public byte State { get; set; }

        /// <summary>Gets or sets the signed timestamp in milliseconds relative to the play, from -2147483648 through 2147483647.</summary>
        public int TimestampMs { get; set; }
    }
}
