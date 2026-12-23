using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Reads signed business codes from JSON numbers or numeric strings and writes numbers.</summary>
    internal sealed class ApiReturnCodeConverter : JsonConverter<ApiReturnCode>
    {
        /// <summary>Reads a business code without requiring a named enum member.</summary>
        /// <param name="reader">The current JSON token.</param>
        /// <param name="typeToConvert">The business code type.</param>
        /// <param name="options">The generated contract options.</param>
        /// <returns>The original signed value as a business code.</returns>
        /// <exception cref="JsonException">The token does not contain a signed 32-bit integer.</exception>
        public override ApiReturnCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var number))
            {
                return (ApiReturnCode)number;
            }
            if (reader.TokenType == JsonTokenType.String && ParseString(reader.GetString()) is { } code)
            {
                return code;
            }
            throw new JsonException("Expected a signed 32-bit business code.");
        }

        /// <summary>Writes the business code in its numeric wire format.</summary>
        /// <param name="writer">The destination JSON writer.</param>
        /// <param name="value">The business code to write.</param>
        /// <param name="options">The generated contract options.</param>
        public override void Write(Utf8JsonWriter writer, ApiReturnCode value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue((int)value);
        }

        /// <summary>Parses the decimal representation shared by status and error responses.</summary>
        /// <param name="text">The string token from the service.</param>
        /// <returns>The numeric code, or null if the text is not a signed integer.</returns>
        internal static ApiReturnCode? ParseString(string? text)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                ? (ApiReturnCode)number
                : null;
        }
    }
}
