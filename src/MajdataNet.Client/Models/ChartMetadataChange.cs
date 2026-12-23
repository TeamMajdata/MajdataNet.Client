#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains only the metadata changed during a synchronization window.</summary>
    public sealed class ChartMetadataChange
    {
        /// <summary>Gets or sets new uploader tags, or null if unchanged.</summary>
        public string[]? Tags { get; set; }

        /// <summary>Gets or sets new community tags, or null if unchanged.</summary>
        public string[]? PublicTags { get; set; }

        /// <summary>Gets or sets the new owner name after a transfer, or null if unchanged.</summary>
        public string? Uploader { get; set; }
    }
}
