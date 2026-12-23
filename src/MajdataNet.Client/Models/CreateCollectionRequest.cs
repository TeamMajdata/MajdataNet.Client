using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a collection to create for the current account.</summary>
    public sealed class CreateCollectionRequest
    {
        /// <summary>Gets or sets the collection name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional description.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Description { get; set; }

        /// <summary>Gets or sets the initial visibility, private by default.</summary>
        public CollectionVisibility Visibility { get; set; }
    }
}
