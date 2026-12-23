using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Optional suspension details in the service’s wire format.</summary>
    internal sealed class BanRequest
    {
        /// <summary>Gets or sets the reason for the suspension.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Reason { get; set; }

        /// <summary>Gets or sets the UTC expiration with millisecond precision.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ExpiresAt { get; set; }
    }
}
