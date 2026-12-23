using System;
using System.Net.Http;

#nullable enable
namespace MajdataNet.Client.Tests.Support
{
    /// <summary>A request snapshot independent of the original disposable content.</summary>
    internal sealed class RecordedRequest
    {
        /// <summary>Gets the HTTP verb.</summary>
        public HttpMethod Method { get; }

        /// <summary>Gets the final outbound URI.</summary>
        public Uri Uri { get; }

        /// <summary>Gets the UTF-8 body, or null if no body was sent.</summary>
        public string? Body { get; }

        /// <summary>Gets the selected request media type.</summary>
        public string? MediaType { get; }

        /// <summary>Gets the requested response media types.</summary>
        public string Accept { get; }

        /// <summary>Gets the requested byte range.</summary>
        public string? Range { get; }

        /// <summary>Gets the sending application's user agent.</summary>
        public string UserAgent { get; }

        /// <summary>Gets whether any session-bearing headers were present.</summary>
        public bool HasSessionHeaders { get; }

        /// <summary>Copies the details asserted by the protocol tests.</summary>
        /// <param name="request">The request passed to the handler.</param>
        /// <param name="body">The body before disposal.</param>
        public RecordedRequest(HttpRequestMessage request, string? body)
        {
            Method = request.Method;
            Uri = request.RequestUri!;
            Body = body;
            MediaType = request.Content?.Headers.ContentType?.MediaType;
            Accept = request.Headers.Accept.ToString();
            Range = request.Headers.Range?.ToString();
            UserAgent = request.Headers.UserAgent.ToString();
            HasSessionHeaders = request.Headers.Contains("Cookie") || request.Headers.Authorization is not null;
        }
    }
}
