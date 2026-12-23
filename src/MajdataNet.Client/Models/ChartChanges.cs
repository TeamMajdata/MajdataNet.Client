using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes changes in an inclusive-start, exclusive-end UTC window.</summary>
    public sealed class ChartChanges
    {
        /// <summary>Gets or sets the exclusive boundary returned by the server for the next synchronization.</summary>
        [JsonRequired]
        public DateTimeOffset To { get; set; }

        /// <summary>Gets or sets whether changes are complete. False requires a full catalog refresh.</summary>
        [JsonRequired]
        public bool IsComplete { get; set; }

        /// <summary>Gets or sets the changes ordered by time and chart identifier.</summary>
        [JsonRequired]
        public ChartChange[] Changes { get; set; } = Array.Empty<ChartChange>();
    }
}
