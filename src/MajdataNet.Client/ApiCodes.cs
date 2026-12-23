#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Named numeric codes for comparing API responses. Unknown and legacy codes remain available as integers.</summary>
    public static class ApiCodes
    {
        /// <summary>The service accepted the operation.</summary>
        public const int Success = 114514;

        /// <summary>The service reported an unspecified failure.</summary>
        public const int Error = -114514;

        /// <summary>A parameter or field is invalid.</summary>
        public const int InvalidValue = 40000;

        /// <summary>A required payload is missing.</summary>
        public const int PayloadRequired = 40001;

        /// <summary>A collection exceeds its allowed size.</summary>
        public const int TooManyElements = 40002;

        /// <summary>A requested item does not exist or is not visible.</summary>
        public const int NoSuchItem = 40400;

        /// <summary>Compatibility signal recognized by MajdataPlay for unsupported endpoints.</summary>
        public const int ApiNotSupported = 40499;

        /// <summary>The item already exists.</summary>
        public const int ItemAlreadyExists = 40900;

        /// <summary>The referenced item was deleted.</summary>
        public const int ItemDeleted = 41000;

        /// <summary>The submitted document exceeds its size limit.</summary>
        public const int PayloadTooLarge = 41300;

        /// <summary>The media format is unsupported.</summary>
        public const int FormatNotSupported = 41500;

        /// <summary>The service is rate limiting requests.</summary>
        public const int TooManyRequests = 42900;

        /// <summary>The operation requires a session.</summary>
        public const int NotLoggedIn = 60000;

        /// <summary>The current sender already has a user session.</summary>
        public const int AlreadyLoggedIn = 60001;

        /// <summary>The operation is not permitted.</summary>
        public const int PermissionDenied = 60002;

        /// <summary>The submitted credentials did not match.</summary>
        public const int InvalidCredentials = 60003;

        /// <summary>The account still requires verification.</summary>
        public const int LoginFailedPendingVerification = 60004;

        /// <summary>The account is banned.</summary>
        public const int LoginFailedUserBanned = 60005;

        /// <summary>The invitation code is invalid.</summary>
        public const int InvalidInviteCode = 60100;

        /// <summary>No password was supplied.</summary>
        public const int PasswordIsEmpty = 60101;

        /// <summary>The email address is invalid.</summary>
        public const int InvalidEmailAddress = 60102;

        /// <summary>The requested username already exists.</summary>
        public const int UsernameAlreadyExists = 60103;

        /// <summary>The requested email address is already in use.</summary>
        public const int EmailAlreadyExists = 60104;
    }
}
