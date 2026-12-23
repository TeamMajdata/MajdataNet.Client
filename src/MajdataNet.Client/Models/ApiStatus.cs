using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains the status body returned by account operations.</summary>
    public sealed class ApiStatus
    {
        /// <summary>Gets or sets the raw business code, distinguishing a missing field from zero.</summary>
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? Code { get; set; }

        /// <summary>Gets or sets the service message.</summary>
        public string? Message { get; set; }
    }
}
