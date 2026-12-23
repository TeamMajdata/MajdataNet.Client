using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Manages an HTTP cookie session and reads profile, score and collection data.</summary>
    public sealed class AccountApi
    {
        /// <summary>The sender for this group of endpoints.</summary>
        private readonly ApiTransport _transport;

        /// <summary>Creates the endpoint group for one session.</summary>
        /// <param name="transport">The session transport.</param>
        internal AccountApi(ApiTransport transport)
        {
            _transport = transport;
        }

        /// <summary>Posts a multipart login form once. The handler stores the returned session cookie.</summary>
        /// <param name="login">The account and caller-prepared credential, with optional email verification.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The login status, or the original denial including its numeric business code.</returns>
        /// <exception cref="ArgumentNullException">The form is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> LoginAsync(LoginRequest login, CancellationToken cancellationToken = default)
        {
            if (login is null)
            {
                throw new ArgumentNullException(nameof(login));
            }
            var form = new MultipartFormDataContent
            {
                { new StringContent(login.Username), "username" },
                { new StringContent(login.PasswordCredential), "password" }
            };
            if (login.RememberMe)
            {
                form.Add(new StringContent("true"), "rememberMe");
            }
            if (login.ChallengeKey is not null)
            {
                form.Add(new StringContent(login.ChallengeKey), "challengeKey");
            }
            if (login.ChallengeCode is { } code)
            {
                form.Add(new StringContent(code.ToString(CultureInfo.InvariantCulture)), "challengeCode");
            }
            var request = _transport.Request(HttpMethod.Post, "account/Login", form);
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.ApiStatus, cancellationToken);
        }

        /// <summary>Logs out the current user while retaining an active cabinet registration.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The status of the logout.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> LogoutAsync(CancellationToken cancellationToken = default)
        {
            var request = _transport.Request(HttpMethod.Post, "account/logout");
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.ApiStatus, cancellationToken);
        }

        /// <summary>Reads the profile of the current account.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The profile, or an error such as 401 for an expired session.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserProfile>> GetProfileAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("account/profile", ProtocolJsonContext.Default.UserProfile, cancellationToken);
        }

        /// <summary>Reads the profile visible to the caller for a named account.</summary>
        /// <param name="username">The unescaped username.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The visible profile or a failure.</returns>
        /// <exception cref="ArgumentException">The username is empty.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserProfile>> GetProfileAsync(string username, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("A username is required.", nameof(username));
            }
            var path = "account/profile?username=" + Uri.EscapeDataString(username);
            return _transport.GetAsync(path, ProtocolJsonContext.Default.UserProfile, cancellationToken);
        }

        /// <summary>Reads all best scores associated with the current account.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The possibly empty score array or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AccountScore[]>> GetScoresAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("account/scores", ProtocolJsonContext.Default.AccountScores, cancellationToken);
        }

        /// <summary>Reads the account's scores matching the supplied filters.</summary>
        /// <param name="query">The filters, encoded as repeated query keys.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The filtered scores or a failure.</returns>
        /// <exception cref="ArgumentNullException">The query is null.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<AccountScore[]>> GetScoresAsync(ScoreQuery query, CancellationToken cancellationToken = default)
        {
            if (query is null)
            {
                throw new ArgumentNullException(nameof(query));
            }
            var path = new QueryString("account/scores");
            foreach (var id in query.ChartIds)
            {
                path.Add("chartId", id.ToString("D"));
            }
            path.AddRange("uploader", query.Uploaders);
            path.AddRange("tag", query.Tags);
            path.AddRange("publicTag", query.PublicTags);
            path.AddRange("hash", query.Hashes);
            if (query.MatchAllFields)
            {
                path.Add("matchMode", "and");
            }
            if (query.MatchAllValues)
            {
                path.Add("fieldMatchMode", "and");
            }
            return _transport.GetAsync(path.ToString(), ProtocolJsonContext.Default.AccountScores, cancellationToken);
        }

        /// <summary>Reads the current account's favorite collections using the host's user agent.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>Favorites and any additional collections selected by the server.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<FavoriteCollection[]>> GetFavoritesAsync(CancellationToken cancellationToken = default)
        {
            return GetFavoritesAsync(false, cancellationToken);
        }

        /// <summary>Reads favorites, optionally requesting system collections.</summary>
        /// <param name="isExtra">Whether to request extra server-provided collections.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>The collections in server order or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<FavoriteCollection[]>> GetFavoritesAsync(bool isExtra, CancellationToken cancellationToken = default)
        {
            const string Route = "account/favorite/collection/list";
            var path = isExtra ? Route + "?isExtra=true" : Route;
            return _transport.GetAsync(path, ProtocolJsonContext.Default.FavoriteCollections, cancellationToken);
        }
    }
}
