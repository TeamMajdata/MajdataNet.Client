using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A collection with its ordered chart identifiers.</summary>
    public sealed class SongCollection
    {
        /// <summary>Gets or sets the collection identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the collection name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner username.</summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the numeric visibility.</summary>
        public CollectionVisibility Visibility { get; set; }

        /// <summary>Gets or sets the ordered chart identifiers.</summary>
        [JsonRequired]
        public Guid[] Items { get; set; } = Array.Empty<Guid>();

        /// <summary>Gets or sets the number of visible entries.</summary>
        public int Count { get; set; }
    }
}
