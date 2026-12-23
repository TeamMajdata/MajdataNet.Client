using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A permanent link to a comment and its nested replies.</summary>
    public sealed class CommentThread
    {
        /// <summary>Gets or sets the discussion root.</summary>
        [JsonRequired]
        public Comment Item { get; set; } = new();

        /// <summary>Gets or sets the order of replies.</summary>
        [JsonRequired]
        public CommentSort Sort { get; set; }
    }
}
