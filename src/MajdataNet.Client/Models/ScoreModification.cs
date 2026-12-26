using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies a play that established or improved at least one field of a best score.</summary>
    public sealed class ScoreModification
    {
        /// <summary>Gets or sets the 24-character identifier of the source play (<c>play_record_id</c>).</summary>
        [JsonRequired]
        [JsonPropertyName("play_record_id")]
        public string PlayRecordId { get; set; } = string.Empty;

        /// <summary>Gets or sets whether this play has a replay. Defaults to false on older servers.</summary>
        public bool HasRecord { get; set; }

        /// <summary>Gets or sets the best-score fields established or improved by the play.</summary>
        public ScoreModificationType Type { get; set; }
    }
}
