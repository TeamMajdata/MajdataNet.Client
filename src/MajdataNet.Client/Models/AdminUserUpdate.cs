using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Specifies changes to an account. Omitted fields stay unchanged.</summary>
    public sealed class AdminUserUpdate
    {
        /// <summary>Gets or sets the new display name.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Nickname { get; set; }

        /// <summary>Gets or sets the new introduction, or an empty string to clear it.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Introduction { get; set; }

        /// <summary>Gets or sets the new email.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Email { get; set; }

        /// <summary>Gets or sets the replacement credential, which invalidates existing sessions.</summary>
        [JsonPropertyName("password")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PasswordCredential { get; set; }
    }
}
