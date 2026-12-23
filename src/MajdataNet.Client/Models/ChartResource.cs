using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a public resource with its lowercase hexadecimal digests.</summary>
    public sealed class ChartResource
    {
        /// <summary>Gets or sets the direct download URL, when supplied.</summary>
        public Uri? Url { get; set; }

        /// <summary>Gets or sets the hexadecimal MD5 digest.</summary>
        public string Md5 { get; set; } = string.Empty;

        /// <summary>Gets or sets the hexadecimal SHA-256 digest.</summary>
        public string Sha256 { get; set; } = string.Empty;

        /// <summary>Gets or sets the length in bytes.</summary>
        public long Length { get; set; }
    }
}
