using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects the ranking metric in a time window.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<PeriodSort>))]
    public enum PeriodSort
    {
        /// <summary>Rank by DX accuracy.</summary>
        [JsonStringEnumMemberName("Acc.DX")]
        DxAccuracy = 0,

        /// <summary>Rank by classic accuracy.</summary>
        [JsonStringEnumMemberName("Acc.Classic")]
        ClassicAccuracy = 1,

        /// <summary>Rank by DX score.</summary>
        [JsonStringEnumMemberName("DXScore")]
        DxScore = 2
    }
}
