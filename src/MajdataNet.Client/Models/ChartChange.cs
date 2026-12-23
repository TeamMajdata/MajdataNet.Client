using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes one chart affected in a change window.</summary>
    public sealed class ChartChange
    {
        /// <summary>Gets or sets the affected chart.</summary>
        [JsonRequired]
        public Guid ChartId { get; set; }

        /// <summary>Gets or sets the numeric change kind.</summary>
        [JsonRequired]
        public ChartChangeKind Kind { get; set; }

        /// <summary>Gets or sets the last change time within this window.</summary>
        public DateTimeOffset ChangedAt { get; set; }

        /// <summary>Gets or sets changed files by wire name. An absent key means unchanged and a null value means removed.</summary>
        public Dictionary<string, ChartResource?>? Resources { get; set; }

        /// <summary>Gets or sets the metadata fields that changed.</summary>
        public ChartMetadataChange? Metadata { get; set; }
    }
}
