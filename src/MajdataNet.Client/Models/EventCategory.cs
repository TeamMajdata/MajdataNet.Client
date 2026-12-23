#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Classifies events using the numeric service values.</summary>
    public enum EventCategory
    {
        /// <summary>University event.</summary>
        University = 1,

        /// <summary>Major competition.</summary>
        Major = 2,

        /// <summary>Personal project.</summary>
        PrivateProject = 3,

        /// <summary>Personal contest.</summary>
        PrivateContest = 4,

        /// <summary>Season event.</summary>
        Season = 5
    }
}
