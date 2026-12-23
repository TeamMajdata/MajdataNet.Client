#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Supplies the form values for account registration. The host obtains the verification and CAPTCHA responses.</summary>
    public sealed class RegistrationRequest
    {
        /// <summary>Gets or sets the requested username.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the credential string also used for login.</summary>
        public string PasswordCredential { get; set; } = string.Empty;

        /// <summary>Gets or sets the address used for email verification.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name.</summary>
        public string Nickname { get; set; } = string.Empty;

        /// <summary>Gets or sets the email challenge identifier.</summary>
        public string ChallengeKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the verification number.</summary>
        public int ChallengeCode { get; set; }

        /// <summary>Gets or sets the verification response supplied by the host.</summary>
        public string TurnstileResponse { get; set; } = string.Empty;
    }
}
