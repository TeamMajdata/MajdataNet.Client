using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects the charts, time window and aggregation for a period ranking.</summary>
    public sealed class PeriodLeaderboardQuery
    {
        /// <summary>Gets or sets the chart identifiers.</summary>
        public Guid[] SongIds { get; set; } = Array.Empty<Guid>();

        /// <summary>Gets or sets the inclusive start of the period.</summary>
        public DateTimeOffset StartTime { get; set; }

        /// <summary>Gets or sets the inclusive end of the period.</summary>
        public DateTimeOffset EndTime { get; set; }

        /// <summary>Gets or sets the metric used for descending order.</summary>
        public PeriodSort SortBy { get; set; }

        /// <summary>Gets or sets the aggregation rule.</summary>
        public PeriodScoreType ScoreType { get; set; }
    }
}
