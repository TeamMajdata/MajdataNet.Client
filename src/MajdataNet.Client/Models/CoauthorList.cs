using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The set of invitations and credits visible to the session.</summary>
    public sealed class CoauthorList
    {
        /// <summary>Gets or sets whether the viewer owns this chart.</summary>
        public bool IsUploader { get; set; }

        /// <summary>Gets or sets the combined limit for pending and accepted credits.</summary>
        public int MaxCredits { get; set; }

        /// <summary>Gets or sets the request verification token for this session and flow.</summary>
        [JsonRequired]
        public string CsrfToken { get; set; } = string.Empty;

        /// <summary>Gets or sets the visible credits and invitations.</summary>
        [JsonRequired]
        public CoauthorEntry[] Entries { get; set; } = Array.Empty<CoauthorEntry>();
    }
}
