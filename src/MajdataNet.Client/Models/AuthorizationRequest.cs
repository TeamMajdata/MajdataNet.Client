using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies a pending cabinet authorization. Read the QR address from the result location.</summary>
    public sealed class AuthorizationRequest
    {
        /// <summary>Gets or sets the opaque authorization identifier.</summary>
        [JsonRequired]
        public string RequestId { get; set; } = string.Empty;
    }
}
