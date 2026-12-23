using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The ordered radar features for a chart difficulty.</summary>
    public sealed class ChartRadar
    {
        /// <summary>Gets or sets the service-defined display order.</summary>
        [JsonRequired]
        public string[] FeatureOrder { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the feature values, including unavailable measurements.</summary>
        [JsonRequired]
        public Dictionary<string, double?> Feature { get; set; } = new();
    }
}
