#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Counts the fifteen judgment grades for one note type. All counts must be nonnegative.</summary>
    public sealed class JudgeInfo
    {
        /// <summary>Gets or sets the number of misses, excluding TOO FAST.</summary>
        public int Miss { get; set; }

        /// <summary>Gets or sets the number of late GOOD judgments.</summary>
        public int LateGood { get; set; }

        /// <summary>Gets or sets the number of late GREAT (3rd) judgments.</summary>
        public int LateGreat3rd { get; set; }

        /// <summary>Gets or sets the number of late GREAT (2nd) judgments.</summary>
        public int LateGreat2nd { get; set; }

        /// <summary>Gets or sets the number of late GREAT judgments.</summary>
        public int LateGreat { get; set; }

        /// <summary>Gets or sets the number of late PERFECT (3rd) judgments.</summary>
        public int LatePerfect3rd { get; set; }

        /// <summary>Gets or sets the number of late PERFECT (2nd) judgments.</summary>
        public int LatePerfect2nd { get; set; }

        /// <summary>Gets or sets the number of critical PERFECT judgments.</summary>
        public int Perfect { get; set; }

        /// <summary>Gets or sets the number of fast PERFECT (2nd) judgments.</summary>
        public int FastPerfect2nd { get; set; }

        /// <summary>Gets or sets the number of fast PERFECT (3rd) judgments.</summary>
        public int FastPerfect3rd { get; set; }

        /// <summary>Gets or sets the number of fast GREAT judgments.</summary>
        public int FastGreat { get; set; }

        /// <summary>Gets or sets the number of fast GREAT (2nd) judgments.</summary>
        public int FastGreat2nd { get; set; }

        /// <summary>Gets or sets the number of fast GREAT (3rd) judgments.</summary>
        public int FastGreat3rd { get; set; }

        /// <summary>Gets or sets the number of fast GOOD judgments.</summary>
        public int FastGood { get; set; }

        /// <summary>Gets or sets the number of TOO FAST judgments, separate from misses.</summary>
        public int TooFast { get; set; }
    }
}
