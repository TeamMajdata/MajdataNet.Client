using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Owns an open resource response. Dispose this object after reading the stream.</summary>
    public sealed class ResourceDownload : IDisposable
    {
        /// <summary>Owns the response stream and the underlying connection lease.</summary>
        private readonly HttpResponseMessage _response;

        /// <summary>Gets the file stream, positioned at the start of the returned range.</summary>
        public Stream Content { get; }

        /// <summary>Gets the declared length of this response body, when supplied.</summary>
        public long? ContentLength { get; }

        /// <summary>Gets the declared response media type.</summary>
        public string? ContentType { get; }

        /// <summary>Gets the actual range on a partial response.</summary>
        public ContentRangeHeaderValue? ContentRange { get; }

        /// <summary>Gets the Base64 SHA-256 header from the service, if visible before following redirects.</summary>
        public string? Sha256Base64 { get; }

        /// <summary>Transfers ownership of a live HTTP response to a download.</summary>
        /// <param name="response">The final response.</param>
        /// <param name="content">The readable response stream.</param>
        /// <param name="sha256">The optional digest from the API.</param>
        internal ResourceDownload(HttpResponseMessage response, Stream content, string? sha256)
        {
            _response = response;
            Content = content;
            ContentLength = response.Content.Headers.ContentLength;
            ContentType = response.Content.Headers.ContentType?.MediaType;
            ContentRange = response.Content.Headers.ContentRange;
            Sha256Base64 = sha256;
        }

        /// <summary>Closes the response and its content stream.</summary>
        public void Dispose()
        {
            _response.Dispose();
        }
    }
}
