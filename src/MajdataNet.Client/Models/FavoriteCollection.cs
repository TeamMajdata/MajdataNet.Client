using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a favorite or server-provided song collection.</summary>
    public sealed class FavoriteCollection
    {
        /// <summary>Gets or sets the collection identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the collection.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the creator name.</summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the collection description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the chart hashes in collection order.</summary>
        [JsonPropertyName("songHashs")]
        public string[] SongHashes { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets whether the collection is a playlist.</summary>
        public bool IsPlayList { get; set; }

        /// <summary>Gets or sets whether a failed song ends the run.</summary>
        public bool IsForceGameover { get; set; }
    }
}
