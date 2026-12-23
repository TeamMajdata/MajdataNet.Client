using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Holds the interaction counters and the current account’s vote for one chart.</summary>
    public sealed class InteractionSummary
    {
        /// <summary>Gets or sets the chart identifier.</summary>
        public Guid ChartId { get; set; }

        /// <summary>Gets or sets the recorded play and download count.</summary>
        public int Plays { get; set; }

        /// <summary>Gets or sets the upvote count minus the downvote count.</summary>
        public int Score { get; set; }

        /// <summary>Gets or sets the number of positive votes.</summary>
        public int Upvotes { get; set; }

        /// <summary>Gets or sets the number of negative votes.</summary>
        public int Downvotes { get; set; }

        /// <summary>Gets or sets the number of live comments including replies.</summary>
        public int Comments { get; set; }

        /// <summary>Gets or sets the personal vote, or zero for guests or no vote.</summary>
        public int MyVote { get; set; }
    }
}
