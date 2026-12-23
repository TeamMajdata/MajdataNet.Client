using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Uses only generated contracts for JSON requests and typed responses.</summary>
    internal static class ApiJson
    {
        /// <summary>Creates a UTF-8 JSON request using the supplied contract.</summary>
        /// <typeparam name="T">The request type.</typeparam>
        /// <param name="value">The request value.</param>
        /// <param name="type">Generated metadata for the root type.</param>
        /// <returns>Disposable request content.</returns>
        /// <exception cref="JsonException">The value cannot be serialized.</exception>
        internal static HttpContent Content<T>(T value, JsonTypeInfo<T> type)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value, type);
            return new ByteArrayContent(bytes)
            {
                Headers =
                {
                    ContentType = new MediaTypeHeaderValue("application/json")
                    {
                        CharSet = "utf-8"
                    }
                }
            };
        }

        /// <summary>Decodes the required JSON root without creating a UTF-16 copy of the body.</summary>
        /// <typeparam name="T">The response type.</typeparam>
        /// <param name="body">UTF-8 JSON bytes.</param>
        /// <param name="type">Generated root metadata.</param>
        /// <returns>The decoded value.</returns>
        /// <exception cref="JsonException">The document is invalid or has a null root.</exception>
        internal static T Read<T>(ReadOnlySpan<byte> body, JsonTypeInfo<T> type) where T : class
        {
            return JsonSerializer.Deserialize(body, type) ?? throw new JsonException("Unexpected null response.");
        }
    }
}
