#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Contains the cabinet fields sent on registration.</summary>
    internal sealed class MachineRegistration
    {
        /// <summary>Gets or sets the cabinet name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }
    }
}
