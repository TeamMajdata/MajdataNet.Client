#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Supplies an optional reviewer explanation.</summary>
    internal sealed class ReviewRequest
    {
        /// <summary>Gets or sets the note for the applicant.</summary>
        public string Note { get; set; } = string.Empty;
    }
}
