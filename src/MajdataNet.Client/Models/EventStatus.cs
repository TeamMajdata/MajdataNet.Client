#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Filters events by the server’s current time.</summary>
    public enum EventStatus
    {
        /// <summary>The start is in the future.</summary>
        Upcoming = 0,

        /// <summary>The event is active.</summary>
        Ongoing = 1,

        /// <summary>The end has passed.</summary>
        Ended = 2
    }
}
