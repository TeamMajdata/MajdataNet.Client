using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies the best score and individual play created by a level-hash submission.</summary>
    public sealed class ScoreSubmissionResult
    {
        /// <summary>Gets or sets the stable identifier of the player's best score for the level.</summary>
        [JsonRequired]
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of this individual play (<c>play_record_id</c>).</summary>
        [JsonRequired]
        [JsonPropertyName("play_record_id")]
        public string PlayRecordId { get; set; } = string.Empty;
    }
}
