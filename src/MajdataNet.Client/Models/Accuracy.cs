using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Holds the two percentage accuracy values of a play.</summary>
    public sealed class Accuracy
    {
        /// <summary>Gets or sets the DX percentage.</summary>
        [JsonPropertyName("dx")]
        public double Dx { get; set; }

        /// <summary>Gets or sets the classic percentage.</summary>
        public double Classic { get; set; }
    }
}
