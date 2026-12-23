using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects what approval will publish.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ApplicationKind>))]
    public enum ApplicationKind
    {
        /// <summary>Create a new event.</summary>
        [JsonStringEnumMemberName("create")]
        Create = 0,

        /// <summary>Replace an existing event.</summary>
        [JsonStringEnumMemberName("update")]
        Update = 1
    }
}
