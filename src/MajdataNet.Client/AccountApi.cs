using MajdataNet.Client.Internal;
using MajdataNet.Client.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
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

        /// <summary>Logs out a particular session belonging to the current account.</summary>
        /// <param name="sessionId">The caller-owned session identifier.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The original service status.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> LogoutAsync(string sessionId, CancellationToken cancellationToken = default)
        {
            var path = "account/logout?sessionId=" + Uri.EscapeDataString(ApiInput.Text(sessionId, nameof(sessionId)));
            var request = _transport.Request(HttpMethod.Post, path);
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.ApiStatus, cancellationToken);
        }

        /// <summary>Reads the effective permissions and groups of the current session.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The session metadata or a failure.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<SessionInfo>> GetSessionAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("account/session", ProtocolJsonContext.Default.SessionInfo, cancellationToken);
        }

        /// <summary>Lists the current account’s sessions.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>All visible sessions, without session credentials.</returns>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<SessionInfo[]>> GetSessionsAsync(CancellationToken cancellationToken = default)
        {
            return _transport.GetAsync("account/sessions", ProtocolJsonContext.Default.Sessions, cancellationToken);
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

        /// <summary>Updates profile fields while leaving the avatar stream open.</summary>
        /// <param name="update">The fields to change. An omitted introduction is preserved, an empty one is cleared.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The revised profile or a failure.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserProfile>> UpdateProfileAsync(ProfileUpdate update,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(update, nameof(update));
            var form = new MultipartFormDataContent();
            if (update.Nickname is not null)
            {
                form.Add(new StringContent(update.Nickname), "nickname");
            }
            if (update.Introduction is not null)
            {
                form.Add(new StringContent(update.Introduction), "introduction");
            }
            if (update.Avatar is not null)
            {
                UploadContent.Add(form, "avatar", update.Avatar, cancellationToken);
            }
            var request = _transport.Request(HttpMethod.Post, "account/profile", form);
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.UserProfile, cancellationToken);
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

        /// <summary>Reads recent plays by username.</summary>
        /// <param name="username">The account name.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>Plays in reverse chronological order.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<RecentPlay[]>> GetRecentAsync(string username,
            CancellationToken cancellationToken = default)
        {
            var path = "account/recent?username=" + Uri.EscapeDataString(ApiInput.Text(username, nameof(username)));
            return _transport.GetAsync(path, ProtocolJsonContext.Default.RecentPlays, cancellationToken);
        }

        /// <summary>Requests a registration email challenge once.</summary>
        /// <param name="email">The address to verify.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The challenge key needed with the code received by email.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<string>> RequestEmailChallengeAsync(string email,
            CancellationToken cancellationToken = default)
        {
            var fields = new Dictionary<string, string>
            {
                ["email"] = ApiInput.Text(email, nameof(email))
            };
            var request = _transport.Request(HttpMethod.Post, "challenge/email", new FormUrlEncodedContent(fields));
            return _transport.SendTextAsync(request, cancellationToken);
        }

        /// <summary>Submits registration fields without creating a login session.</summary>
        /// <param name="registration">A completed registration form.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The registered account profile or a validation error.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<UserProfile>> RegisterAsync(RegistrationRequest registration,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(registration, nameof(registration));
            var fields = new Dictionary<string, string>
            {
                ["username"] = ApiInput.Text(registration.Username, nameof(registration.Username)),
                ["password"] = ApiInput.Text(registration.PasswordCredential, nameof(registration.PasswordCredential)),
                ["email"] = ApiInput.Text(registration.Email, nameof(registration.Email)),
                ["nickname"] = ApiInput.Text(registration.Nickname, nameof(registration.Nickname)),
                ["challengeKey"] = ApiInput.Text(registration.ChallengeKey, nameof(registration.ChallengeKey)),
                ["challengeCode"] = registration.ChallengeCode.ToString(CultureInfo.InvariantCulture),
                ["cf-turnstile-response"] = ApiInput.Text(registration.TurnstileResponse, nameof(registration.TurnstileResponse))
            };
            var request = _transport.Request(HttpMethod.Post, "account/register", new FormUrlEncodedContent(fields));
            return _transport.SendJsonAsync(request, ProtocolJsonContext.Default.UserProfile, cancellationToken);
        }

        /// <summary>Requests an email challenge for account recovery.</summary>
        /// <param name="email">The address entered by the user.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A challenge key. A successful response does not confirm account existence.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<string>> RequestPasswordResetAsync(string email,
            CancellationToken cancellationToken = default)
        {
            var path = "account/password-reset/request?email=" + Uri.EscapeDataString(ApiInput.Text(email, nameof(email)));
            return _transport.SendTextAsync(_transport.Request(HttpMethod.Post, path), cancellationToken);
        }

        /// <summary>Confirms a password reset using the emailed verification code.</summary>
        /// <param name="reset">The verified address, challenge and replacement credential.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The result of a single confirmation attempt.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult> ConfirmPasswordResetAsync(PasswordResetRequest reset,
            CancellationToken cancellationToken = default)
        {
            ApiInput.Required(reset, nameof(reset));
            var fields = new Dictionary<string, string>
            {
                ["email"] = ApiInput.Text(reset.Email, nameof(reset.Email)),
                ["newPassword"] = ApiInput.Text(reset.NewPasswordCredential, nameof(reset.NewPasswordCredential)),
                ["challengeKey"] = ApiInput.Text(reset.ChallengeKey, nameof(reset.ChallengeKey)),
                ["challengeCode"] = reset.ChallengeCode.ToString(CultureInfo.InvariantCulture)
            };
            var request = _transport.Request(HttpMethod.Post, "account/password-reset/confirm", new FormUrlEncodedContent(fields));
            return _transport.SendEmptyAsync(request, HttpStatusCode.OK, cancellationToken);
        }

        /// <summary>Adds eligible collections to favorites.</summary>
        /// <param name="collectionIds">The collection IDs in the request body.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The service status.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> AddFavoritesAsync(string[] collectionIds,
            CancellationToken cancellationToken = default)
        {
            var json = ProtocolJsonContext.Default;
            var content = ApiJson.Content(ApiInput.Required(collectionIds, nameof(collectionIds)), json.Strings);
            var request = _transport.Request(HttpMethod.Post, "account/favorite/collection/diff", content);
            return _transport.SendJsonAsync(request, json.ApiStatus, cancellationToken);
        }

        /// <summary>Removes collections from favorites using a DELETE with a JSON array.</summary>
        /// <param name="collectionIds">The collection IDs in the request body.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>The service status.</returns>
        /// <exception cref="ArgumentException">A required field is missing.</exception>
        /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
        public Task<ApiResult<ApiStatus>> RemoveFavoritesAsync(string[] collectionIds,
            CancellationToken cancellationToken = default)
        {
            var json = ProtocolJsonContext.Default;
            var content = ApiJson.Content(ApiInput.Required(collectionIds, nameof(collectionIds)), json.Strings);
            var request = _transport.Request(HttpMethod.Delete, "account/favorite/collection/diff", content);
            return _transport.SendJsonAsync(request, json.ApiStatus, cancellationToken);
        }
    }
}
