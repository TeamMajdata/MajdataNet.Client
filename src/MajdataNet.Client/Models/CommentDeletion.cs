using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The result of deleting or moderating a comment.</summary>
    public sealed class CommentDeletion
    {
        /// <summary>Gets or sets whether the change succeeded.</summary>
        [JsonRequired]
        public bool Ok { get; set; }

        /// <summary>Gets or sets whether the service removed the entire record.</summary>
        [JsonRequired]
        public bool Purged { get; set; }
    }
}
