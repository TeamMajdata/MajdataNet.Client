using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Details for administrator account creation.</summary>
    public sealed class AdminCreateUser
    {
        /// <summary>Gets or sets the new username.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the exact credential accepted by the service.</summary>
        [JsonPropertyName("password")]
        public string PasswordCredential { get; set; } = string.Empty;

        /// <summary>Gets or sets the new email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional display name.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Nickname { get; set; }
    }
}
