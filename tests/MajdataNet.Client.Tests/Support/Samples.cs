using System;

#nullable enable
namespace MajdataNet.Client.Tests.Support
{
    /// <summary>Provides stable synthetic identifiers and times for request assertions.</summary>
    internal static class Samples
    {
        /// <summary>An ObjectId used for account, message and collection routes.</summary>
        internal const string Id = "0123456789abcdef01234567";

        /// <summary>A Base64 chart hash containing all reserved characters used by the format.</summary>
        internal const string Hash = "u/+9gjE3eW1Xv+7aHzaQ0w==";

        /// <summary>Gets the workflow identifier, distinct from the chart identifier.</summary>
        internal static Guid InvitationId { get; } = Guid.Parse("22222222-2222-4222-8222-222222222222");

        /// <summary>Gets an instant with sub-millisecond precision and a non-UTC offset.</summary>
        internal static DateTimeOffset Start { get; } = new DateTimeOffset(2026, 12, 23, 0, 0, 0, 123, TimeSpan.FromHours(8)).AddTicks(4567);
    }
}
