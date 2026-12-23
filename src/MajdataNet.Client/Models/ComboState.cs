#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>A numeric combo achievement.</summary>
    public enum ComboState
    {
        /// <summary>No combo achievement.</summary>
        None = 0,

        /// <summary>Full combo.</summary>
        FC = 1,

        /// <summary>Full combo plus.</summary>
        FCPlus = 2,

        /// <summary>All perfect.</summary>
        AP = 3,

        /// <summary>All perfect plus.</summary>
        APPlus = 4
    }
}
