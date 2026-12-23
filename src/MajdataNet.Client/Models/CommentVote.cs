using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The score and saved vote for a comment.</summary>
    public sealed class CommentVote
    {
        /// <summary>Gets or sets the updated score.</summary>
        [JsonRequired]
        public int Score { get; set; }

        /// <summary>Gets or sets the saved vote.</summary>
        [JsonRequired]
        public int MyVote { get; set; }
    }
}
