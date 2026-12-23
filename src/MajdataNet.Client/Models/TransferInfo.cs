using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The current owner’s transfer management view.</summary>
    public sealed class TransferInfo
    {
        /// <summary>Gets or sets the request verification token for this session and flow.</summary>
        [JsonRequired]
        public string CsrfToken { get; set; } = string.Empty;

        /// <summary>Gets or sets the current offer or null if no transfer is pending.</summary>
        public PendingTransfer? Pending { get; set; }
    }
}
