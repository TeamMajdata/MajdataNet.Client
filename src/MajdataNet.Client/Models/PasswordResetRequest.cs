#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Supplies the email challenge and replacement credential for account recovery.</summary>
    public sealed class PasswordResetRequest
    {
        /// <summary>Gets or sets the verified address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the exact replacement credential.</summary>
        public string NewPasswordCredential { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier returned by the password reset request.</summary>
        public string ChallengeKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the verification number.</summary>
        public int ChallengeCode { get; set; }
    }
}
