using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Confirms that the service stored the submitted JSON document.</summary>
    public sealed class SettingsReceipt
    {
        /// <summary>Gets or sets the owner of the settings.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the Base64-encoded UTF-8 document.</summary>
        [JsonRequired]
        public string UserSettingJson { get; set; } = string.Empty;
    }
}
