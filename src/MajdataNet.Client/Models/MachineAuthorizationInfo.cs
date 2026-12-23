using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes the recipient of a pending cabinet authorization.</summary>
    public sealed class MachineAuthorizationInfo
    {
        /// <summary>Gets or sets the grantee type.</summary>
        [JsonRequired]
        public string Grantee { get; set; } = string.Empty;

        /// <summary>Gets or sets the cabinet information.</summary>
        [JsonRequired]
        public MachineInfo GranteeInfo { get; set; } = new();
    }
}
