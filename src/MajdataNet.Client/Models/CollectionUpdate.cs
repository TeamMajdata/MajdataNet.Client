using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Specifies a partial metadata change and an optional full replacement of the ordered chart list.</summary>
    public sealed class CollectionUpdate
    {
        /// <summary>Gets or sets the new name.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name { get; set; }

        /// <summary>Gets or sets the new description, including an empty string to clear it.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Description { get; set; }

        /// <summary>Gets or sets the new visibility.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public CollectionVisibility? Visibility { get; set; }

        /// <summary>Gets or sets the complete replacement list, or null to preserve the current list.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid[]? Items { get; set; }
    }
}
