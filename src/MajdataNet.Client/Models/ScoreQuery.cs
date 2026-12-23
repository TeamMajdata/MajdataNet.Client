using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Filters the signed-in account’s scores. Values in a field are encoded as repeated parameters.</summary>
    public sealed class ScoreQuery
    {
        /// <summary>Gets or sets chart identifiers.</summary>
        public Guid[] ChartIds { get; set; } = Array.Empty<Guid>();

        /// <summary>Gets or sets uploader names.</summary>
        public string[] Uploaders { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets uploader tags.</summary>
        public string[] Tags { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets community tags.</summary>
        public string[] PublicTags { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets raw Base64 chart hashes.</summary>
        public string[] Hashes { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets whether different filters are combined using AND.</summary>
        public bool MatchAllFields { get; set; }

        /// <summary>Gets or sets whether the values of each filter are combined using AND.</summary>
        public bool MatchAllValues { get; set; }
    }
}
