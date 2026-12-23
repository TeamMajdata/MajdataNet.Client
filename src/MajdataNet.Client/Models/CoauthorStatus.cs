using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Represents the expected state of a coauthor entry.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<CoauthorStatus>))]
    public enum CoauthorStatus
    {
        /// <summary>An outstanding invitation.</summary>
        [JsonStringEnumMemberName("Pending")]
        Pending = 0,

        /// <summary>An accepted coauthor credit.</summary>
        [JsonStringEnumMemberName("Accepted")]
        Accepted = 1
    }
}
