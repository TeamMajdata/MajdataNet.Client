using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The result of updating an existing collection.</summary>
    public sealed class CollectionUpdateResult
    {
        /// <summary>Gets or sets the business code returned by the collection update.</summary>
        public ApiReturnCode Code { get; set; }

        /// <summary>Gets or sets the service message.</summary>
        public string? Message { get; set; }

        /// <summary>Gets or sets the collection after the update.</summary>
        [JsonRequired]
        public SongCollection Collection { get; set; } = new();
    }
}
