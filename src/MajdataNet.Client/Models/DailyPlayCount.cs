using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The number of plays on a UTC calendar day.</summary>
    public sealed class DailyPlayCount
    {
        /// <summary>Gets or sets the UTC date in yyyy-MM-dd format.</summary>
        [JsonRequired]
        public string Date { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of plays.</summary>
        [JsonRequired]
        public int Count { get; set; }
    }
}
