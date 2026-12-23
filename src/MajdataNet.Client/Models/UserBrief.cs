#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies an account using its public display fields.</summary>
    public sealed class UserBrief
    {
        /// <summary>Gets or sets the public account identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the login name used to link to the public profile.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional nickname.</summary>
        public string? Nickname { get; set; }

        /// <summary>Gets or sets the optional avatar identifier.</summary>
        public string? AvatarId { get; set; }
    }
}
