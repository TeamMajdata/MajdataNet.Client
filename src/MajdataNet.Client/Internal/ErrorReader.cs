using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Interprets the different failure formats emitted by the service and by HTTP.</summary>
    internal static class ErrorReader
    {
        /// <summary>Preserves a non-success status even if the error body is absent or malformed.</summary>
        /// <param name="response">The failed HTTP response.</param>
        /// <param name="body">Its UTF-8 body.</param>
        /// <param name="mayChangeState">Whether the operation can have side effects.</param>
        /// <returns>Structured failure details, falling back to the HTTP reason.</returns>
        internal static ApiError Read(HttpResponseMessage response, ReadOnlyMemory<byte> body, bool mayChangeState)
        {
            var message = response.ReasonPhrase ?? response.StatusCode.ToString();
            var unknown = mayChangeState && (int)response.StatusCode >= 500 && response.StatusCode != HttpStatusCode.NotImplemented;
            if (body.IsEmpty)
            {
                return new ApiError(ApiErrorKind.Http, message, unknown);
            }
            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    var code = root.TryGetProperty("code", out var field) ? ReadCode(field) : null;
                    var detail = ReadString(root, "message") ?? ReadString(root, "detail") ?? ReadString(root, "title");
                    return new ApiError(ApiErrorKind.Http, detail ?? message, unknown, code, ReadValidationErrors(root));
                }
                return new ApiError(ApiErrorKind.Http, root.ToString(), unknown, ReadCode(root));
            }
            catch (JsonException)
            {
                // Some servers return plain text. Do not expose large proxy pages as diagnostics.
                if (body.Length <= 4096)
                {
                    var text = Encoding.UTF8.GetString(body.Span).Trim();
                    if (text.Length != 0 && text[0] != '<')
                    {
                        message = text;
                    }
                }
                return new ApiError(ApiErrorKind.Http, message, unknown);
            }
        }

        /// <summary>Identifies expected transport and response decoding exceptions.</summary>
        /// <param name="exception">The failure.</param>
        /// <returns>True for exceptions represented by an API result.</returns>
        internal static bool CanHandle(Exception exception)
        {
            return exception is HttpRequestException or IOException or TimeoutException
                or OperationCanceledException or JsonException or DecoderFallbackException;
        }

        /// <summary>Classifies a transport or payload failure without logging request data.</summary>
        /// <param name="exception">A recognized exception other than caller cancellation.</param>
        /// <param name="mayChangeState">Whether the request can have side effects.</param>
        /// <returns>The corresponding client error.</returns>
        internal static ApiError FromException(Exception exception, bool mayChangeState)
        {
            return exception switch
            {
                OperationCanceledException or TimeoutException =>
                    new ApiError(ApiErrorKind.Timeout, "The HTTP operation timed out.", mayChangeState),
                JsonException or DecoderFallbackException =>
                    new ApiError(ApiErrorKind.InvalidResponse, "The response did not match the expected format.", mayChangeState),
                _ => new ApiError(ApiErrorKind.Transport, "The HTTP operation could not be completed.", mayChangeState)
            };
        }

        /// <summary>Reads either numeric codes or their legacy decimal string representation.</summary>
        /// <param name="element">The value to inspect.</param>
        /// <returns>The business code, including unnamed values, or null for an invalid integer.</returns>
        private static ApiReturnCode? ReadCode(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var number))
            {
                return (ApiReturnCode)number;
            }
            if (element.ValueKind == JsonValueKind.String
                && int.TryParse(element.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                return (ApiReturnCode)number;
            }
            return null;
        }

        /// <summary>Reads an optional string member without coercing other JSON types.</summary>
        /// <param name="root">The enclosing object.</param>
        /// <param name="name">The wire name.</param>
        /// <returns>The string, or null when omitted or of another type.</returns>
        private static string? ReadString(JsonElement root, string name)
        {
            return root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }

        /// <summary>Extracts ASP.NET field errors while tolerating unrelated properties.</summary>
        /// <param name="root">The problem details object.</param>
        /// <returns>A mapping of fields to messages, or null for an absent error map.</returns>
        private static Dictionary<string, string[]>? ReadValidationErrors(JsonElement root)
        {
            if (!root.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            var result = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (var field in errors.EnumerateObject())
            {
                if (field.Value.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }
                var messages = new List<string>();
                foreach (var entry in field.Value.EnumerateArray())
                {
                    if (entry.ValueKind == JsonValueKind.String)
                    {
                        messages.Add(entry.GetString()!);
                    }
                }
                result[field.Name] = messages.ToArray();
            }
            return result;
        }
    }
}
