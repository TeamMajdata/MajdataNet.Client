#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects a legacy chart interaction.</summary>
    public enum InteractionType
    {
        /// <summary>A positive vote.</summary>
        Like = 0,

        /// <summary>A negative vote.</summary>
        Dislike = 1,

        /// <summary>A comment or reply.</summary>
        Comment = 2
    }
}
