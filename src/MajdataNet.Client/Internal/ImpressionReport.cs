using System;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Associates impressions with the source of the recommendations.</summary>
    internal sealed class ImpressionReport
    {
        /// <summary>Gets or sets the protocol source name.</summary>
        public string Source { get; set; } = string.Empty;

        /// <summary>Gets or sets the chart hashes.</summary>
        public string[] ChartHashes { get; set; } = Array.Empty<string>();
    }
}
