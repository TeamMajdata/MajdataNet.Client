using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Describes an operation, retaining only response headers needed by the protocol.</summary>
    public class ApiResult
    {
        /// <summary>Gets whether the expected response was received and decoded.</summary>
        public bool IsSuccess => Error is null;

        /// <summary>Gets the HTTP status, or null when no request was needed or no response was received.</summary>
        public HttpStatusCode? StatusCode { get; }

        /// <summary>Gets the server-provided resource or authorization location, which can be relative.</summary>
        public Uri? Location { get; }

        /// <summary>Gets the suggested delay or retry date when present.</summary>
        public RetryConditionHeaderValue? RetryAfter { get; }

        /// <summary>Gets the failure information, or null on success.</summary>
        public ApiError? Error { get; }

        /// <summary>Records the common status of a successful aggregate operation.</summary>
        /// <param name="statusCode">The shared status, or null when no request was needed.</param>
        internal ApiResult(HttpStatusCode? statusCode)
        {
            StatusCode = statusCode;
        }

        /// <summary>Copies the metadata before the HTTP response is released.</summary>
        /// <param name="response">The response, if received.</param>
        /// <param name="error">The failure, if any.</param>
        internal ApiResult(HttpResponseMessage? response, ApiError? error)
        {
            StatusCode = response?.StatusCode;
            Location = response?.Headers.Location;
            RetryAfter = response?.Headers.RetryAfter;
            Error = error;
        }
    }
}
