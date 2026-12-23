#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Selects who can view a collection.</summary>
    public enum CollectionVisibility
    {
        /// <summary>Only the owner can see it.</summary>
        Private = 0,

        /// <summary>Anyone can see it.</summary>
        Public = 1
    }
}
