#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Identifies the judgment windows used for one play, in MajdataPlay order.</summary>
    public enum JudgeStyle
    {
        /// <summary>The standard judgment style (DEFAULT).</summary>
        Default = 0,

        /// <summary>The MAJI judgment style.</summary>
        Maji = 1,

        /// <summary>The GACHI judgment style.</summary>
        Gachi = 2,

        /// <summary>The GORI judgment style.</summary>
        Gori = 3
    }
}
