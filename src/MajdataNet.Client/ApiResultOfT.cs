using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Contains either a typed successful response or a protocol or transport error.</summary>
    /// <typeparam name="T">The non-null success type.</typeparam>
    public sealed class ApiResult<T> : ApiResult where T : class
    {
        /// <summary>Gets the decoded value on success, or null on failure.</summary>
        public T? Value { get; }

        /// <summary>Creates a successful result from multiple batches.</summary>
        /// <param name="value">The combined payload.</param>
        /// <param name="statusCode">The status shared by all batches, or null for an empty input.</param>
        internal ApiResult(T value, HttpStatusCode? statusCode)
            : base(statusCode)
        {
            Value = value;
        }

        /// <summary>Creates a successful result.</summary>
        /// <param name="response">The response, or null for a local empty result.</param>
        /// <param name="value">The parsed payload.</param>
        internal ApiResult(HttpResponseMessage? response, T value)
            : base(response, null)
        {
            Value = value;
        }

        /// <summary>Creates a failed result.</summary>
        /// <param name="response">The response, if any.</param>
        /// <param name="error">The failure information.</param>
        internal ApiResult(HttpResponseMessage? response, ApiError error)
            : base(response, error)
        {
        }

        /// <summary>Retrieves the successful value without throwing for unsuccessful responses.</summary>
        /// <param name="value">The value on success, or null otherwise.</param>
        /// <returns>True if the operation succeeded.</returns>
        public bool TryGetValue([NotNullWhen(true)] out T? value)
        {
            value = Value;
            return value is not null;
        }
    }
}
