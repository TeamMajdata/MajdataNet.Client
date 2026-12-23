#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes a chart after its vote has been saved.</summary>
    public sealed class VoteResult
    {
        /// <summary>Gets or sets the resulting score.</summary>
        public int Score { get; set; }

        /// <summary>Gets or sets the positive vote count.</summary>
        public int Upvotes { get; set; }

        /// <summary>Gets or sets the negative vote count.</summary>
        public int Downvotes { get; set; }

        /// <summary>Gets or sets the saved vote.</summary>
        public int MyVote { get; set; }
    }
}
