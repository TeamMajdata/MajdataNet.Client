using System;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Writes event dates with the precision required by the service.</summary>
    internal sealed class MillisecondTimestampConverter : JsonConverter<DateTimeOffset>
    {
        /// <summary>Reads an ISO 8601 time with an offset.</summary>
        /// <param name="reader">The current JSON token.</param>
        /// <param name="typeToConvert">The requested date type.</param>
        /// <param name="options">The generated contract options.</param>
        /// <returns>The timestamp with its offset.</returns>
        /// <exception cref="JsonException">The token is not a valid timestamp.</exception>
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String || !reader.TryGetDateTimeOffset(out var timestamp))
            {
                throw new JsonException("Expected a date and time.");
            }
            return timestamp;
        }

        /// <summary>Writes an instant as UTC with three fractional digits.</summary>
        /// <param name="writer">The destination JSON writer.</param>
        /// <param name="value">The time to normalize.</param>
        /// <param name="options">The generated contract options.</param>
        public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(ApiInput.Timestamp(value));
        }
    }
}
