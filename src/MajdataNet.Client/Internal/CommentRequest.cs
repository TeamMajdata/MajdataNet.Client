using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Contains a new top-level comment or reply.</summary>
    internal sealed class CommentRequest
    {
        /// <summary>Gets or sets the comment text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional parent identifier.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ParentId { get; set; }
    }
}
