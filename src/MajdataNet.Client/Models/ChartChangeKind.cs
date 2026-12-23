#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>The server operation recorded for a chart.</summary>
    public enum ChartChangeKind
    {
        /// <summary>The chart was added.</summary>
        Added = 0,

        /// <summary>The metadata or files changed.</summary>
        Modified = 1,

        /// <summary>The chart was removed.</summary>
        Deleted = 2
    }
}
