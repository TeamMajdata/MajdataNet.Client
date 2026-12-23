using System;
using System.IO;
using System.Net.Http.Headers;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes one caller-owned multipart file. The stream is read from its current position.</summary>
    public sealed class UploadFile
    {
        /// <summary>Gets the wire filename, without local directory components.</summary>
        public string FileName { get; }

        /// <summary>Gets the stream the caller must keep open until the request completes.</summary>
        public Stream Content { get; }

        /// <summary>Gets the media type sent for this part.</summary>
        public string ContentType { get; }

        /// <summary>Defines a file without opening or taking ownership of any local storage.</summary>
        /// <param name="fileName">A single filename including its extension.</param>
        /// <param name="content">A readable stream.</param>
        /// <param name="contentType">The file's media type.</param>
        /// <exception cref="ArgumentException">The filename, stream or media type is invalid.</exception>
        public UploadFile(string fileName, Stream content, string contentType = "application/octet-stream")
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or ".."
                || fileName.IndexOfAny(new[] { '/', '\\', '"', '\r', '\n', '\0' }) >= 0)
            {
                throw new ArgumentException("Use a filename without directory components.", nameof(fileName));
            }
            if (content is null || !content.CanRead)
            {
                throw new ArgumentException("A readable stream is required.", nameof(content));
            }
            if (!MediaTypeHeaderValue.TryParse(contentType, out _))
            {
                throw new ArgumentException("A valid media type is required.", nameof(contentType));
            }
            FileName = fileName;
            Content = content;
            ContentType = contentType;
        }
    }
}
