#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Groups a play's judgment counts by note type. Each group starts with zero counts.</summary>
    public sealed class JudgeDetail
    {
        /// <summary>Gets or sets the judgments for TAP notes.</summary>
        public JudgeInfo Tap { get; set; } = new();

        /// <summary>Gets or sets the judgments for HOLD notes, including TOUCH HOLD.</summary>
        public JudgeInfo Hold { get; set; } = new();

        /// <summary>Gets or sets the judgments for SLIDE notes.</summary>
        public JudgeInfo Slide { get; set; } = new();

        /// <summary>Gets or sets the judgments for BREAK notes.</summary>
        public JudgeInfo Break { get; set; } = new();

        /// <summary>Gets or sets the judgments for TOUCH notes.</summary>
        public JudgeInfo Touch { get; set; } = new();
    }
}
