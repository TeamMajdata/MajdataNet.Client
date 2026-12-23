using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Adds and removes a subset of chart tags in one request.</summary>
    public sealed class TagChanges
    {
        /// <summary>Gets or sets the tags to append if absent.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? Add { get; set; }

        /// <summary>Gets or sets the tags to delete if present.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? Remove { get; set; }
    }
}
