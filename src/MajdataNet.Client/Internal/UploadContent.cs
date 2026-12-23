using MajdataNet.Client.Models;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Streams a multipart part without transferring ownership of the caller's stream to HttpClient.</summary>
    internal sealed class UploadContent : HttpContent
    {
        /// <summary>The readable stream for this part.</summary>
        private readonly Stream _source;

        /// <summary>Cancellation for the .NET Standard serialization overload.</summary>
        private readonly CancellationToken _token;

        /// <summary>Configures the headers of a single upload.</summary>
        /// <param name="file">The file descriptor.</param>
        /// <param name="token">Cancels copying the file.</param>
        private UploadContent(UploadFile file, CancellationToken token)
        {
            _source = file.Content;
            _token = token;
            Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
        }

        /// <summary>Appends the file under the specified form field.</summary>
        /// <param name="form">The multipart request.</param>
        /// <param name="key">The service's form field name.</param>
        /// <param name="file">The file and wire filename.</param>
        /// <param name="token">Cancels the copy.</param>
        internal static void Add(MultipartFormDataContent form, string key, UploadFile file, CancellationToken token)
        {
            form.Add(new UploadContent(file, token), key, file.FileName);
        }

        /// <summary>Copies the input directly to the transport.</summary>
        /// <param name="stream">The HTTP output stream.</param>
        /// <param name="context">Optional transport metadata.</param>
        /// <returns>The asynchronous copy operation.</returns>
        /// <exception cref="IOException">A stream failed.</exception>
        /// <exception cref="System.OperationCanceledException">The caller canceled the upload.</exception>
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            return _source.CopyToAsync(stream, 81920, _token);
        }

        /// <summary>Reports the remaining length for seekable streams only.</summary>
        /// <param name="length">Bytes remaining or zero when unknown.</param>
        /// <returns>Whether the length is known.</returns>
        protected override bool TryComputeLength(out long length)
        {
            length = _source.CanSeek ? _source.Length - _source.Position : 0;
            return _source.CanSeek && length >= 0;
        }
    }
}
