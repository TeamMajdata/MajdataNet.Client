using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The player rating and the individual scores used for the calculation.</summary>
    public sealed class PlayerRating
    {
        /// <summary>Gets or sets the display order for the features.</summary>
        [JsonRequired]
        public string[] FeatureOrder { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the weighted average features.</summary>
        [JsonRequired]
        public Dictionary<string, double> Feature { get; set; } = new();

        /// <summary>Gets or sets the contributing chart identifiers.</summary>
        [JsonRequired]
        public Guid[] Charts { get; set; } = Array.Empty<Guid>();

        /// <summary>Gets or sets the detailed best scores selected by the server.</summary>
        public AccountScore[] Best { get; set; } = Array.Empty<AccountScore>();

        /// <summary>Gets or sets the eligible score count.</summary>
        public int ScoreCount { get; set; }

        /// <summary>Gets or sets the number of contributing charts.</summary>
        public int ChartCount { get; set; }
    }
}
