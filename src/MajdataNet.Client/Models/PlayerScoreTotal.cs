#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>An account’s summed personal bests.</summary>
    public sealed class PlayerScoreTotal
    {
        /// <summary>Gets or sets the player identifier.</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the public username.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the summed accuracy values.</summary>
        public Accuracy Acc { get; set; } = new();

        /// <summary>Gets or sets the current public profile if available.</summary>
        public UserBrief? Player { get; set; }
    }
}
