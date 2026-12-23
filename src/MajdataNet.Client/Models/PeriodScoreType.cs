using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Controls how plays contribute to a period leaderboard.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<PeriodScoreType>))]
    public enum PeriodScoreType
    {
        /// <summary>Sum every play.</summary>
        [JsonStringEnumMemberName("total")]
        Total = 0,

        /// <summary>Sum the best result for each distinct level hash.</summary>
        [JsonStringEnumMemberName("best")]
        Best = 1
    }
}
