#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Specifies optional filters for a catalog request.</summary>
    public sealed class ChartListQuery
    {
        /// <summary>Gets or sets the server sort key, such as timep, hotp or scorep.</summary>
        public string? Sort { get; set; }

        /// <summary>Gets or sets the raw search term, including any server search prefix.</summary>
        public string? Search { get; set; }

        /// <summary>Gets or sets the zero-based page, or null for an unpaged ordinary list.</summary>
        public int? Page { get; set; }

        /// <summary>Gets or sets whether to request a recent ranking.</summary>
        public bool IsRanking { get; set; }
    }
}
