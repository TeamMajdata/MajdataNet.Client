using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Reports chart existence and any score and interaction history.</summary>
    public sealed class ChartHashStatus
    {
        /// <summary>Gets or sets the queried Base64 hash.</summary>
        [JsonRequired]
        public string Hash { get; set; } = string.Empty;

        /// <summary>Gets or sets whether there is a current chart.</summary>
        [JsonRequired]
        public bool Exists { get; set; }

        /// <summary>Gets or sets whether a saved level hash has scores.</summary>
        public bool HasHistoricalScores { get; set; }

        /// <summary>Gets or sets whether the current chart has interaction history.</summary>
        public bool HasHistoricalInteract { get; set; }

        /// <summary>Gets or sets the current chart if present.</summary>
        public Chart? Chart { get; set; }
    }
}
