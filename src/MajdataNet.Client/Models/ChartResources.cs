#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Lists the files stored for a chart. Missing files are null.</summary>
    public sealed class ChartResources
    {
        /// <summary>Gets or sets the chart text file.</summary>
        public ChartResource? Maidata { get; set; }

        /// <summary>Gets or sets the audio track.</summary>
        public ChartResource? Track { get; set; }

        /// <summary>Gets or sets the background video.</summary>
        public ChartResource? Video { get; set; }

        /// <summary>Gets or sets the original cover image.</summary>
        public ChartResource? CoverArt { get; set; }

        /// <summary>Gets or sets the reduced cover image.</summary>
        public ChartResource? Thumbnail { get; set; }
    }
}
