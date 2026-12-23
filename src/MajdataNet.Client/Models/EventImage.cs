using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies an uploaded event banner.</summary>
    public sealed class EventImage
    {
        /// <summary>Gets or sets the complete storage key including the directory.</summary>
        [JsonRequired]
        public string ImageKey { get; set; } = string.Empty;
    }
}
