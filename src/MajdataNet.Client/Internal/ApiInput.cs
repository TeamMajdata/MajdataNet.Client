using MajdataNet.Client.Models;
using System;
using System.Globalization;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Validates and encodes values shared by endpoint groups.</summary>
    internal static class ApiInput
    {
        /// <summary>Requires a non-null input object.</summary>
        /// <typeparam name="T">The input type.</typeparam>
        /// <param name="value">The supplied value.</param>
        /// <param name="name">The public parameter name.</param>
        /// <returns>The original object.</returns>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        internal static T Required<T>(T? value, string name) where T : class
        {
            return value ?? throw new ArgumentNullException(name);
        }

        /// <summary>Checks a required string without trimming its contents.</summary>
        /// <param name="value">The supplied string.</param>
        /// <param name="name">The public parameter name.</param>
        /// <returns>The original nonblank string.</returns>
        /// <exception cref="ArgumentException">The string is blank.</exception>
        internal static string Text(string? value, string name)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A nonblank value is required.", name);
            }
            return value;
        }

        /// <summary>Encodes an untrusted value as one URI path segment, including Base64 slashes.</summary>
        /// <param name="value">The unescaped segment.</param>
        /// <param name="name">The public parameter name.</param>
        /// <returns>A single escaped path segment.</returns>
        /// <exception cref="ArgumentException">The segment is blank or refers to a directory.</exception>
        internal static string Segment(string value, string name)
        {
            if (value is "." or "..")
            {
                throw new ArgumentException("A dot segment cannot identify a resource.", name);
            }
            return Uri.EscapeDataString(Text(value, name));
        }

        /// <summary>Resolves a comment sort to its query parameter value.</summary>
        /// <param name="sort">The requested order.</param>
        /// <returns>The lowercase wire value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The sort is invalid.</exception>
        internal static string CommentOrder(CommentSort sort)
        {
            return sort switch
            {
                CommentSort.Best => "best",
                CommentSort.Top => "top",
                CommentSort.New => "new",
                CommentSort.Old => "old",
                CommentSort.Controversial => "controversial",
                _ => throw new ArgumentOutOfRangeException(nameof(sort))
            };
        }

        /// <summary>Formats timestamps with the server's maximum three fractional digits.</summary>
        /// <param name="time">The time with its original offset.</param>
        /// <returns>The equivalent UTC timestamp truncated to milliseconds.</returns>
        internal static string Timestamp(DateTimeOffset time)
        {
            return time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        }
    }
}
