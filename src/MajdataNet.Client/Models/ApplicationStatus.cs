using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Represents the current state of an event application.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ApplicationStatus>))]
    public enum ApplicationStatus
    {
        /// <summary>Awaiting review.</summary>
        [JsonStringEnumMemberName("pending")]
        Pending = 0,

        /// <summary>Approved and published.</summary>
        [JsonStringEnumMemberName("approved")]
        Approved = 1,

        /// <summary>Declined by the reviewer.</summary>
        [JsonStringEnumMemberName("rejected")]
        Rejected = 2,

        /// <summary>Withdrawn by the applicant.</summary>
        [JsonStringEnumMemberName("withdrawn")]
        Withdrawn = 3
    }
}
