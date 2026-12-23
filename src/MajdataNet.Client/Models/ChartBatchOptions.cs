#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Limits request sizes and parallelism when retrieving chart details.</summary>
    public sealed class ChartBatchOptions
    {
        /// <summary>Gets or sets the maximum number of distinct identifiers sent per request.</summary>
        public int BatchSize { get; set; } = 500;

        /// <summary>Gets or sets the maximum number of simultaneous batch requests.</summary>
        public int MaxConcurrency { get; set; } = 4;
    }
}
