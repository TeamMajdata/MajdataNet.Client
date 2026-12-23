using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies the audience of an inbox message.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<MessageKind>))]
    public enum MessageKind
    {
        /// <summary>A private conversation.</summary>
        [JsonStringEnumMemberName("private")]
        Private = 0,

        /// <summary>A site-wide administrator announcement.</summary>
        [JsonStringEnumMemberName("broadcast")]
        Broadcast = 1,

        /// <summary>An administrator notification sent to a single account.</summary>
        [JsonStringEnumMemberName("notification")]
        Notification = 2
    }
}
