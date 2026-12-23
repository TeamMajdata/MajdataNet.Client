using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes the result of a single cabinet authorization poll.</summary>
    public sealed class AuthorizationCheck
    {
        /// <summary>Gets or sets the one-time response credential on success. The HTTP handler maintains the session cookie.</summary>
        public Guid? Token { get; set; }

        /// <summary>Gets or sets the delegated profile, when authorization was granted.</summary>
        public UserProfile? UserInfo { get; set; }

        /// <summary>Gets whether the service returned a pending authorization instead of a grant.</summary>
        [JsonIgnore]
        public bool IsPending { get; internal set; }
    }
}
