#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Contains the body of an outgoing message.</summary>
    internal sealed class MessageRequest
    {
        /// <summary>Gets or sets the trimmed message text.</summary>
        public string Content { get; set; } = string.Empty;
    }
}
