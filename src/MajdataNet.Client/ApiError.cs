using System.Collections.Generic;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Preserves a failed operation without exposing session cookies or request credentials.</summary>
    public sealed class ApiError
    {
        /// <summary>Gets the category of the failure.</summary>
        public ApiErrorKind Kind { get; }

        /// <summary>Gets the raw service code, including legacy and unknown values, or null if absent.</summary>
        public int? Code { get; }

        /// <summary>Gets the service message, problem detail, or a local failure description.</summary>
        public string Message { get; }

        /// <summary>Gets the validation errors keyed by parameter or property, if returned.</summary>
        public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; }

        /// <summary>Gets whether a state-changing request may have completed despite the error. Do not replay it blindly.</summary>
        public bool OutcomeUnknown { get; }

        /// <summary>Constructs the failure information returned to a caller.</summary>
        /// <param name="kind">The failure category.</param>
        /// <param name="message">The relevant diagnostic.</param>
        /// <param name="outcomeUnknown">Whether the operation may already have taken effect.</param>
        /// <param name="code">The original numeric service code.</param>
        /// <param name="validationErrors">Optional model-binding errors.</param>
        internal ApiError(ApiErrorKind kind, string message, bool outcomeUnknown = false, int? code = null,
            IReadOnlyDictionary<string, string[]>? validationErrors = null)
        {
            Kind = kind;
            Message = message;
            OutcomeUnknown = outcomeUnknown;
            Code = code;
            ValidationErrors = validationErrors;
        }
    }
}
