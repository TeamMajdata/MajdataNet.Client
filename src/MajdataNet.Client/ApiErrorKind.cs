#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Classifies the reason an operation did not return a usable value.</summary>
    public enum ApiErrorKind
    {
        /// <summary>The service returned an unsuccessful HTTP status.</summary>
        Http = 0,

        /// <summary>The success status, headers or payload did not match the endpoint contract.</summary>
        InvalidResponse = 1,

        /// <summary>The transport timed out without caller cancellation.</summary>
        Timeout = 2,

        /// <summary>The connection failed or the response could not be read.</summary>
        Transport = 3
    }
}
