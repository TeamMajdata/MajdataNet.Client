using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Holds the form fields for a single password login.</summary>
    public sealed class LoginRequest
    {
        /// <summary>Gets the account name or email.</summary>
        public string Username { get; }

        /// <summary>Gets the exact credential string used at registration. The client does not transform it.</summary>
        public string PasswordCredential { get; }

        /// <summary>Gets or sets whether the service should create a persistent session.</summary>
        public bool RememberMe { get; set; }

        /// <summary>Gets or sets the email challenge key for an unverified account.</summary>
        public string? ChallengeKey { get; set; }

        /// <summary>Gets or sets the verification code for the challenge.</summary>
        public int? ChallengeCode { get; set; }

        /// <summary>Creates a login form with a caller-prepared credential.</summary>
        /// <param name="username">The account name or email.</param>
        /// <param name="passwordCredential">The exact credential sent to the login endpoint.</param>
        /// <exception cref="ArgumentException">A required credential is empty.</exception>
        public LoginRequest(string username, string passwordCredential)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("An account name or email is required.", nameof(username));
            }
            if (string.IsNullOrEmpty(passwordCredential))
            {
                throw new ArgumentException("A credential is required.", nameof(passwordCredential));
            }
            Username = username;
            PasswordCredential = passwordCredential;
        }
    }
}
