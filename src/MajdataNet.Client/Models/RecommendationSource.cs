#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies the surface that served a recommendation.</summary>
    public enum RecommendationSource
    {
        /// <summary>The game feed.</summary>
        PlayFeed = 0,

        /// <summary>The website feed.</summary>
        Feed = 1,

        /// <summary>Related songs, for impression reporting only.</summary>
        Related = 2
    }
}
