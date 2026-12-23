using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A coauthor invitation visible to its recipient.</summary>
    public sealed class CoauthorPreview
    {
        /// <summary>Gets or sets the song title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the song artist.</summary>
        public string Artist { get; set; } = string.Empty;

        /// <summary>Gets or sets the displayed designer.</summary>
        public string Designer { get; set; } = string.Empty;

        /// <summary>Gets or sets the current uploader.</summary>
        public string Uploader { get; set; } = string.Empty;

        /// <summary>Gets or sets the request verification token for this session and flow.</summary>
        [JsonRequired]
        public string CsrfToken { get; set; } = string.Empty;

        /// <summary>Gets or sets the current attribution state.</summary>
        [JsonRequired]
        public CoauthorStatus Status { get; set; }
    }
}
