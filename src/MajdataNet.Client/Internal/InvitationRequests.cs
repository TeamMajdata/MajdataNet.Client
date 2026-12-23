using System;
using System.Net.Http;

#nullable enable
namespace MajdataNet.Client.Internal
{
    /// <summary>Shares the search and antiforgery conventions of both invitation workflows.</summary>
    internal static class InvitationRequests
    {
        /// <summary>Builds a case-sensitive username prefix search.</summary>
        /// <param name="route">The invitation collection route.</param>
        /// <param name="prefix">The unescaped username prefix.</param>
        /// <returns>The relative path with its query.</returns>
        /// <exception cref="ArgumentException">The prefix is blank or exceeds 24 characters.</exception>
        internal static string Search(string route, string prefix)
        {
            ApiInput.Text(prefix, nameof(prefix));
            if (prefix.Length > 24)
            {
                throw new ArgumentOutOfRangeException(nameof(prefix));
            }
            var path = new QueryString(route + "/search");
            path.Add("q", prefix);
            return path.ToString();
        }

        /// <summary>Attaches an antiforgery token to exactly one session request.</summary>
        /// <param name="transport">The session used to read the management view or preview.</param>
        /// <param name="method">The mutation verb.</param>
        /// <param name="path">The relative route.</param>
        /// <param name="csrfToken">The token from the corresponding view.</param>
        /// <returns>A request owned by the send operation.</returns>
        /// <exception cref="ArgumentException">The token is blank or contains a line break.</exception>
        internal static HttpRequestMessage Create(ApiTransport transport, HttpMethod method, string path, string csrfToken)
        {
            ApiInput.Text(csrfToken, nameof(csrfToken));
            if (csrfToken.Contains('\r') || csrfToken.Contains('\n'))
            {
                throw new ArgumentException("A single header value is required.", nameof(csrfToken));
            }
            var request = transport.Request(method, path);
            request.Headers.Add("RequestVerificationToken", csrfToken);
            return request;
        }
    }
}
