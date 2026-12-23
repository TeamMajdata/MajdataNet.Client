using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The transfer recipient’s preview before deciding.</summary>
    public sealed class TransferPreview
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

        /// <summary>Gets or sets whether to credit the previous owner after transfer.</summary>
        [JsonRequired]
        public bool KeepOriginalOwnerAsCoauthor { get; set; }
    }
}
