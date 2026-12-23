#nullable enable
namespace MajdataNet.Client.Models
{
    /// <summary>Contains the service status returned by an operation.</summary>
    public sealed class ApiStatus
    {
        /// <summary>Gets or sets the business code, or null when the service omits it.</summary>
        public ApiReturnCode? Code { get; set; }

        /// <summary>Gets or sets the service message.</summary>
        public string? Message { get; set; }
    }
}
