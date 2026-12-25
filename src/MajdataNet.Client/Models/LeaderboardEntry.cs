using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Describes one player on a chart leaderboard.</summary>
    public sealed class LeaderboardEntry
    {
        /// <summary>Gets or sets the stable best-score identifier, or an empty string from an older server.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the ordered plays that established or improved best values.</summary>
        public ScoreModification[] Modifications { get; set; } = Array.Empty<ScoreModification>();

        /// <summary>Gets or sets the public player profile.</summary>
        public UserProfile Player { get; set; } = new();

        /// <summary>Gets or sets the DX accuracy percentage.</summary>
        public double Acc { get; set; }

        /// <summary>Gets or sets the combo grade.</summary>
        public ComboState ComboState { get; set; }

        /// <summary>Gets or sets the timestamp associated with the score.</summary>
        public DateTimeOffset Timestamp { get; set; }

        /// <summary>Gets or sets the User-Agent of the last play to set a personal best in any metric, if known.</summary>
        public string? UserAgent { get; set; }
    }
}
