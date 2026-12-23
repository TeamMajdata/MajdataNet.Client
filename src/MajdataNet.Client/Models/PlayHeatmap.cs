using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Lifetime play count and a sparse UTC daily series.</summary>
    public sealed class PlayHeatmap
    {
        /// <summary>Gets or sets the all-time play count.</summary>
        [JsonRequired]
        public long Total { get; set; }

        /// <summary>Gets or sets the days with recorded plays in the requested window.</summary>
        [JsonRequired]
        public DailyPlayCount[] Daily { get; set; } = Array.Empty<DailyPlayCount>();
    }
}
