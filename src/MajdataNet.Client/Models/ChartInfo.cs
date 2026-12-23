using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Combines catalog metadata, downloadable files and level identities.</summary>
    public sealed class ChartInfo
    {
        /// <summary>Gets or sets the chart that owns these resources.</summary>
        [JsonRequired]
        public Chart Metadata { get; set; } = new();

        /// <summary>Gets or sets the resource descriptors, if available.</summary>
        public ChartResources? Resources { get; set; }

        /// <summary>Gets or sets level hashes indexed from zero with null for absent levels, or an empty array on older servers.</summary>
        public string?[] LevelHashes { get; set; } = Array.Empty<string?>();
    }
}
