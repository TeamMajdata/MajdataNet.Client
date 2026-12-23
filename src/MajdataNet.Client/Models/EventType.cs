using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects the navigation target of an event banner.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<EventType>))]
    public enum EventType
    {
        /// <summary>Open a complete HTTP or HTTPS URL.</summary>
        [JsonStringEnumMemberName("outerLink")]
        OuterLink = 0,

        /// <summary>Open the event tag.</summary>
        [JsonStringEnumMemberName("eventTag")]
        EventTag = 1,

        /// <summary>Open a user space.</summary>
        [JsonStringEnumMemberName("space")]
        Space = 2,

        /// <summary>Open the season collection.</summary>
        [JsonStringEnumMemberName("season")]
        Season = 3
    }
}
