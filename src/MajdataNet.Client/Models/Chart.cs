using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a chart in the catalog, recommendations or a chart information response.</summary>
    public sealed class Chart
    {
        /// <summary>Gets or sets the chart identifier.</summary>
        [JsonRequired]
        public Guid Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the artist.</summary>
        public string Artist { get; set; } = string.Empty;

        /// <summary>Gets or sets the chart designer.</summary>
        public string Designer { get; set; } = string.Empty;

        /// <summary>Gets or sets the uploader description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets difficulty labels indexed from zero, including unpopulated slots.</summary>
        public string?[] Levels { get; set; } = Array.Empty<string?>();

        /// <summary>Gets or sets the uploader username.</summary>
        public string Uploader { get; set; } = string.Empty;

        /// <summary>Gets or sets the uploader account identifier, when present.</summary>
        [JsonPropertyName("uploaderID")]
        public string? UploaderId { get; set; }

        /// <summary>Gets or sets the credited collaborators, when provided.</summary>
        public UserBrief[]? Coauthors { get; set; }

        /// <summary>Gets or sets the upload time.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Gets or sets the Base64 chart hash used by favorites and legacy scores.</summary>
        public string Hash { get; set; } = string.Empty;

        /// <summary>Gets or sets tags selected by the uploader.</summary>
        public string[] Tags { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets tags selected by the community.</summary>
        public string[] PublicTags { get; set; } = Array.Empty<string>();
    }
}
