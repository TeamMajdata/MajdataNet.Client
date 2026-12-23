using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>The intended recipient and transfer-specific attribution choice.</summary>
    internal sealed class InvitationTarget
    {
        /// <summary>Gets or sets the recipient account identifier.</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the explicit transfer choice, omitted for coauthor invitations.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? KeepOriginalOwnerAsCoauthor { get; set; }
    }
}
