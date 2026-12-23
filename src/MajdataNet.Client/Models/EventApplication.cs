using System;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The proposal, participants and review status of an event application.</summary>
    public sealed class EventApplication
    {
        /// <summary>Gets or sets the application identifier.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the requested operation.</summary>
        [JsonRequired]
        public ApplicationKind Kind { get; set; }

        /// <summary>Gets or sets the current application state.</summary>
        [JsonRequired]
        public ApplicationStatus Status { get; set; }

        /// <summary>Gets or sets the proposed event.</summary>
        [JsonRequired]
        public EventInfo Event { get; set; } = new();

        /// <summary>Gets or sets the applicant account identifier.</summary>
        public string ApplicantId { get; set; } = string.Empty;

        /// <summary>Gets or sets the applicant username.</summary>
        public string ApplicantUsername { get; set; } = string.Empty;

        /// <summary>Gets or sets the original submission time.</summary>
        public DateTimeOffset SubmittedAt { get; set; }

        /// <summary>Gets or sets the last change time.</summary>
        public DateTimeOffset UpdatedAt { get; set; }

        /// <summary>Gets or sets the reviewer account identifier.</summary>
        public string? ReviewerId { get; set; }

        /// <summary>Gets or sets the review time.</summary>
        public DateTimeOffset? ReviewedAt { get; set; }

        /// <summary>Gets or sets the optional reviewer note.</summary>
        public string? ReviewNote { get; set; }
    }
}
