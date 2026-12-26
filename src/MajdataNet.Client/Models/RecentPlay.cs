using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a play in the recent history of a named account.</summary>
    public sealed class RecentPlay
    {
        /// <summary>Gets or sets the play identifier, or an empty string from an older server.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the individual play identifier, or an empty string from an older server.</summary>
        public string PlayRecordId { get; set; } = string.Empty;

        /// <summary>Gets or sets whether this play has a replay. Defaults to false on older servers.</summary>
        public bool HasRecord { get; set; }

        /// <summary>Gets or sets the chart identifier.</summary>
        [JsonRequired]
        public Guid ChartId { get; set; }

        /// <summary>Gets or sets the song title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the artist.</summary>
        public string Artist { get; set; } = string.Empty;

        /// <summary>Gets or sets the chart designer.</summary>
        public string Designer { get; set; } = string.Empty;

        /// <summary>Gets or sets the uploader.</summary>
        public string Uploader { get; set; } = string.Empty;

        /// <summary>Gets or sets the displayed level label.</summary>
        public string? Difficulty { get; set; }

        /// <summary>Gets or sets the zero-based difficulty index.</summary>
        public int Level { get; set; }

        /// <summary>Gets or sets the recorded DX accuracy.</summary>
        public double Acc { get; set; }

        /// <summary>Gets or sets the recorded combo grade.</summary>
        public ComboState ComboState { get; set; }

        /// <summary>Gets or sets the time of the play.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Gets or sets the User-Agent sent for this play, if known.</summary>
        public string? UserAgent { get; set; }
    }
}
