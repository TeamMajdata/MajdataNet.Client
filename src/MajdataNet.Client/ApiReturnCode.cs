#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Identifies a MajdataNET business result independently of the HTTP status code.</summary>
    /// <remarks>Older and newer servers may return numeric values without a named member.</remarks>
    public enum ApiReturnCode
    {
        /// <summary>The service accepted the operation.</summary>
        Success = 114514,

        /// <summary>The service reported an unspecified failure.</summary>
        Error = -114514,

        /// <summary>A parameter or field is invalid.</summary>
        InvalidValue = 40000,

        /// <summary>A required payload is missing.</summary>
        PayloadRequired = 40001,

        /// <summary>A collection exceeds its allowed size.</summary>
        TooManyElements = 40002,

        /// <summary>A requested item does not exist or is not visible.</summary>
        NoSuchItem = 40400,

        /// <summary>Compatibility signal recognized by MajdataPlay for unsupported endpoints.</summary>
        ApiNotSupported = 40499,

        /// <summary>The item already exists.</summary>
        ItemAlreadyExists = 40900,

        /// <summary>The referenced item was deleted.</summary>
        ItemDeleted = 41000,

        /// <summary>The submitted document exceeds its size limit.</summary>
        PayloadTooLarge = 41300,

        /// <summary>The media format is unsupported.</summary>
        FormatNotSupported = 41500,

        /// <summary>The service is rate limiting requests.</summary>
        TooManyRequests = 42900,

        /// <summary>The operation requires a session.</summary>
        NotLoggedIn = 60000,

        /// <summary>The current sender already has a user session.</summary>
        AlreadyLoggedIn = 60001,

        /// <summary>The operation is not permitted.</summary>
        PermissionDenied = 60002,

        /// <summary>The submitted credentials did not match.</summary>
        InvalidCredentials = 60003,

        /// <summary>The account still requires verification.</summary>
        LoginFailedPendingVerification = 60004,

        /// <summary>The account is banned.</summary>
        LoginFailedUserBanned = 60005,

        /// <summary>The invitation code is invalid.</summary>
        InvalidInviteCode = 60100,

        /// <summary>No password was supplied.</summary>
        PasswordIsEmpty = 60101,

        /// <summary>The email address is invalid.</summary>
        InvalidEmailAddress = 60102,

        /// <summary>The requested username already exists.</summary>
        UsernameAlreadyExists = 60103,

        /// <summary>The requested email address is already in use.</summary>
        EmailAlreadyExists = 60104
    }
}
