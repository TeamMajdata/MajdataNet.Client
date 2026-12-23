#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains the optional multipart fields to change in the current profile.</summary>
    public sealed class ProfileUpdate
    {
        /// <summary>Gets or sets the new display name, or null to leave it unchanged.</summary>
        public string? Nickname { get; set; }

        /// <summary>Gets or sets the new introduction, an empty string to clear it, or null to keep it.</summary>
        public string? Introduction { get; set; }

        /// <summary>Gets or sets the avatar file, or null to keep the existing picture.</summary>
        public UploadFile? Avatar { get; set; }
    }
}
