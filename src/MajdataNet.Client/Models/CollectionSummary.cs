using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A single collection listing without its chart list.</summary>
    public sealed class CollectionSummary
    {
        /// <summary>Gets or sets the collection identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the collection name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the owner username.</summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the description when supplied.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the number of chart entries.</summary>
        public int Count { get; set; }
    }
}
