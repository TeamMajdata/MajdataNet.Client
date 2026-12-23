using MajdataNet.Client.Models;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Wraps the proposed event only on initial submission.</summary>
    internal sealed class ApplicationSubmission
    {
        /// <summary>Gets or sets the requested operation.</summary>
        public ApplicationKind Kind { get; set; }

        /// <summary>Gets or sets the full proposal.</summary>
        public EventDraft Event { get; set; } = new();
    }
}
