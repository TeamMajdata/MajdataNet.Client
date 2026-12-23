using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects the order of a chart discussion.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<CommentSort>))]
    public enum CommentSort
    {
        /// <summary>Recommended comments first.</summary>
        [JsonStringEnumMemberName("best")]
        Best = 0,

        /// <summary>Highest net score first.</summary>
        [JsonStringEnumMemberName("top")]
        Top = 1,

        /// <summary>Newest comments first.</summary>
        [JsonStringEnumMemberName("new")]
        New = 2,

        /// <summary>Oldest comments first.</summary>
        [JsonStringEnumMemberName("old")]
        Old = 3,

        /// <summary>Most controversial comments first.</summary>
        [JsonStringEnumMemberName("controversial")]
        Controversial = 4
    }
}
