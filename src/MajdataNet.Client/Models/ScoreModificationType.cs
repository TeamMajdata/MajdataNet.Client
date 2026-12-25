using System;

#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies the best-score fields established or improved by one play.</summary>
    [Flags]
    public enum ScoreModificationType
    {
        /// <summary>No best-score field changed.</summary>
        None = 0,

        /// <summary>The DX accuracy was established or improved.</summary>
        DxAccuracy = 1,

        /// <summary>The classic accuracy was established or improved.</summary>
        ClassicAccuracy = 2,

        /// <summary>The DX score was established or improved.</summary>
        DxScore = 4,

        /// <summary>The combo state was established or improved.</summary>
        ComboState = 8,

        /// <summary>The play created the best score and established all four fields.</summary>
        Initial = 16
    }
}
