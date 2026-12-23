#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Describes the target vote rather than a relative change.</summary>
    internal sealed class VoteRequest
    {
        /// <summary>Gets or sets the desired vote.</summary>
        public int Value { get; set; }
    }
}
