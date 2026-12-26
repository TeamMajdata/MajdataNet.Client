using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Checks account forms, public fields and user-specific results.</summary>
    public sealed class AccountTests
    {
        /// <summary>Checks multipart field names, optional verification and caller-owned credentials.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LoginPostsSuppliedCredentialAndChallenge()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"code":114514,"message":"ok"}""");
            var form = new LoginRequest("test+user@example.invalid", "prepared-value")
            {
                RememberMe = true,
                ChallengeKey = "key+&",
                ChallengeCode = 123456
            };
            var result = await session.Client.Account.LoginAsync(form);
            Assert.True(result.IsSuccess);
            Assert.Equal(ApiReturnCode.Success, result.Value!.Code);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/account/Login");
            Assert.Equal("multipart/form-data", request.MediaType);
            Assert.NotNull(request.Body);
            var body = request.Body.Replace("\"", string.Empty, StringComparison.Ordinal);
            Assert.Contains("name=username\r\n\r\ntest+user@example.invalid", body);
            Assert.Contains("name=password\r\n\r\nprepared-value", body);
            Assert.Contains("name=rememberMe\r\n\r\ntrue", body);
            Assert.Contains("name=challengeKey\r\n\r\nkey+&", body);
            Assert.Contains("name=challengeCode\r\n\r\n123456", body);
        }

        /// <summary>Checks typed login denials and preserves legacy and unknown wire values.</summary>
        /// <param name="status">HTTP denial status.</param>
        /// <param name="code">Raw code returned by the service.</param>
        /// <param name="expected">The business code exposed to the caller.</param>
        /// <returns>The completed assertion task.</returns>
        [Theory]
        [InlineData(401, 60003, ApiReturnCode.InvalidCredentials)]
        [InlineData(403, 60001, ApiReturnCode.AlreadyLoggedIn)]
        [InlineData(403, 60004, ApiReturnCode.LoginFailedPendingVerification)]
        [InlineData(403, 60005, ApiReturnCode.LoginFailedUserBanned)]
        [InlineData(403, 0, (ApiReturnCode)0)]
        [InlineData(403, 11, (ApiReturnCode)11)]
        [InlineData(403, 12, (ApiReturnCode)12)]
        [InlineData(403, 69012, (ApiReturnCode)69012)]
        public async Task LoginPreservesBusinessDenials(int status, int code, ApiReturnCode expected)
        {
            using var session = new TestSession();
            session.Api.Enqueue((HttpStatusCode)status, $$"""{"code":{{code}},"message":"denied"}""");
            var result = await session.Client.Account.LoginAsync(new LoginRequest("user", "prepared"));
            Assert.False(result.IsSuccess);
            Assert.Equal((HttpStatusCode)status, result.StatusCode);
            Assert.Equal(expected, result.Error!.Code);
            Assert.Equal("denied", result.Error.Message);
            var request = Assert.Single(session.Api.Requests);
            Assert.DoesNotContain("challenge", request.Body);
            Assert.DoesNotContain("rememberMe", request.Body);
        }

        /// <summary>Checks logout of the current session without credentials in the body or URL.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LogoutTargetsOnlyTheCurrentSession()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"code":114514,"message":"ok"}""");
            var result = await session.Client.Account.LogoutAsync();
            Assert.Equal("ok", result.Value!.Message);
            Assert.Null(session.Api.Single(HttpMethod.Post, "/api3/api/account/logout").Body);
        }

        /// <summary>Checks current and named profile requests, including an omitted legacy ID.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ProfilesDecodePrivateAndPublicShapes()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"user","nickname":"蓝","introduction":"hi",
                 "email":"test@example.invalid","avatarId":"avatar","joinDate":"2026-07-15T08:00:00+08:00"}
                """);
            session.Api.Enqueue(HttpStatusCode.OK, """{"username":"a +&b","email":null}""");
            var current = await session.Client.Account.GetProfileAsync();
            var profile = await session.Client.Account.GetProfileAsync("a +&b");
            Assert.Equal("蓝", current.Value!.Nickname);
            Assert.Equal("hi", current.Value.Introduction);
            Assert.Equal("avatar", current.Value.AvatarId);
            Assert.Equal("0123456789abcdef01234567", current.Value.Id);
            Assert.Equal(TimeSpan.FromHours(8), current.Value.JoinDate.Offset);
            Assert.Equal("a +&b", profile.Value!.Username);
            Assert.Null(profile.Value.Id);
            Assert.Null(profile.Value.Email);
            var requests = session.Api.Requests;
            Assert.Equal("/api3/api/account/profile", requests[0].Uri.PathAndQuery);
            Assert.Equal("/api3/api/account/profile?username=a%20%2B%26b", requests[1].Uri.PathAndQuery);
            Assert.All(requests, request => Assert.Equal(HttpMethod.Get, request.Method));
        }

        /// <summary>Checks numeric grades, large scores, repeated parameters and Base64 escaping.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ScoresFilterAndDecode()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"123456789012345678901234","modifications":[{"play_record_id":"abcdefabcdefabcdefabcdef","type":5,"hasRecord":true}],
                  "dxScore":5000000000,"acc":{"dx":100.5,"classic":102.1},"chartLevel":4,"comboState":3,
                  "hash":"a+/=","levelHash":"abc","userAgent":"TestPlayer/2.1",
                  "chartInfo":{"id":"11111111-1111-4111-8111-111111111111"}}]
                """);
            var result = await session.Client.Account.GetScoresAsync(new ScoreQuery
            {
                ChartIds = [TestSession.ChartId],
                Uploaders = ["name"],
                Tags = ["a", "b"],
                PublicTags = ["a&b"],
                Hashes = ["a+/="],
                MatchAllFields = true,
                MatchAllValues = true
            });
            var score = Assert.Single(result.Value!);
            Assert.Equal(5000000000L, score.DxScore);
            Assert.Equal(100.5, score.Acc.Dx);
            Assert.Equal(ComboState.AP, score.ComboState);
            Assert.Equal("TestPlayer/2.1", score.UserAgent);
            Assert.Equal("123456789012345678901234", score.Id);
            var modification = Assert.Single(score.Modifications);
            Assert.Equal("abcdefabcdefabcdefabcdef", modification.PlayRecordId);
            Assert.True(modification.HasRecord);
            Assert.Equal(ScoreModificationType.DxAccuracy | ScoreModificationType.DxScore, modification.Type);
            Assert.Equal(TestSession.ChartId, score.ChartInfo!.Id);
            session.Api.Single(HttpMethod.Get, $"/api3/api/account/scores?chartId={TestSession.ChartId:D}"
                + "&uploader=name&tag=a&tag=b&publicTag=a%26b&hash=a%2B%2F%3D&matchMode=and&fieldMatchMode=and");
        }

        /// <summary>Checks the difference between a valid empty collection and a missing session.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EmptyScoresAreDistinctFromNotLoggedIn()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            session.Api.Enqueue(HttpStatusCode.Unauthorized);
            var empty = await session.Client.Account.GetScoresAsync();
            var denied = await session.Client.Account.GetScoresAsync();
            Assert.True(empty.TryGetValue(out var array));
            Assert.Empty(array);
            Assert.False(denied.TryGetValue(out _));
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            Assert.Null(denied.Error!.Code);
            Assert.All(session.Api.Requests, request => Assert.Equal("/api3/api/account/scores", request.Uri.PathAndQuery));
        }

        /// <summary>Checks the historical songHashs spelling and optional system collection flag.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task FavoritesPreserveOrderedHashes()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"c","createdBy":"user","name":"demo","songHashs":["h2","h1"],"isPlayList":true,"isForceGameover":true}]
                """);
            session.Api.Enqueue(HttpStatusCode.OK, "[]");
            var result = await session.Client.Account.GetFavoritesAsync();
            var collection = Assert.Single(result.Value!);
            Assert.True(collection.IsPlayList && collection.IsForceGameover);
            Assert.Equal(new[] { "h2", "h1" }, collection.SongHashes);
            Assert.Equal("TestHost/1.0", session.Api.Single(HttpMethod.Get, "/api3/api/account/favorite/collection/list").UserAgent);
            Assert.True((await session.Client.Account.GetFavoritesAsync(true)).IsSuccess);
            Assert.Equal("?isExtra=true", session.Api.Requests[1].Uri.Query);
        }

        /// <summary>Rejects missing required form values locally.</summary>
        [Fact]
        public void LoginRequiresBothFields()
        {
            Assert.Throws<ArgumentException>(() => new LoginRequest("", "prepared"));
            Assert.Throws<ArgumentException>(() => new LoginRequest("name", ""));
        }
    }
}
