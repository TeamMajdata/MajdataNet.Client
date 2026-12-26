using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies registration, password challenges, profile updates and session details.</summary>
    public sealed class AccountManagementTests
    {
        /// <summary>Verifies GET account/recent and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RecentPlaysKeepLevelAccuracyAndChartIdentity()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"123456789012345678901234","playRecordId":"123456789012345678901234","hasRecord":true,
                "chartId":"11111111-1111-4111-8111-111111111111","title":"Example","difficulty":"13+","level":4,
                "acc":100.235,"comboState":3,"userAgent":"TestPlayer/2.2 (desktop)","timestamp":"2026-12-22T16:00:00.123Z"}]
                """);

            var result = await session.Client.Account.GetRecentAsync("a b");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/account/recent?username=a%20b");
            Assert.Null(request.Body);
            var play = Assert.Single(result.Value!);
            Assert.Equal("123456789012345678901234", play.Id);
            Assert.Equal(play.Id, play.PlayRecordId);
            Assert.True(play.HasRecord);
            Assert.Equal(TestSession.ChartId, play.ChartId);
            Assert.Equal(100.235, play.Acc);
            Assert.Equal(ComboState.AP, play.ComboState);
            Assert.Equal("TestPlayer/2.2 (desktop)", play.UserAgent);
            Assert.Equal("13+", play.Difficulty);
        }

        /// <summary>Verifies GET account/session and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SessionRetainsUnsignedPermissionsAndEffectiveGroups()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","permissions":18446744073709551615,"groups":["eventOrganizer"],
                "geneTime":"2026-12-22T16:00:00.123Z","remoteIP":"192.0.2.5","remoteIPHistory":["192.0.2.3"]}
                """);

            var result = await session.Client.Account.GetSessionAsync();

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/account/session");
            Assert.Null(request.Body);
            Assert.Equal(ulong.MaxValue, result.Value!.Permissions);
            Assert.Equal("eventOrganizer", Assert.Single(result.Value.Groups));
            Assert.Equal("192.0.2.5", result.Value.RemoteIp);
            Assert.Equal("192.0.2.3", Assert.Single(result.Value.RemoteIpHistory!));
        }

        /// <summary>Verifies GET account/sessions and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SessionListAllowsMissingGroupAndDebugFields()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","expiredTime":"2026-12-22T16:00:00.123Z"}]
                """);

            var result = await session.Client.Account.GetSessionsAsync();

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/account/sessions");
            Assert.Null(request.Body);
            var item = Assert.Single(result.Value!);
            Assert.Equal(Samples.Id, item.Id);
            Assert.Empty(item.Groups);
            Assert.Null(item.RemoteIpHistory);
            Assert.Equal(123, item.ExpiredTime.Millisecond);
        }

        /// <summary>Verifies POST account/password-reset/request and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task PasswordChallengeUsesTheEmailQueryAndReadsPlainText()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "challenge+/=", "text/plain");

            var result = await session.Client.Account.RequestPasswordResetAsync("a+b@example.invalid");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post,
                "/api3/api/account/password-reset/request?email=a%2Bb%40example.invalid");
            Assert.Null(request.Body);
            Assert.Equal("challenge+/=", result.Value);
            Assert.Equal("text/plain", request.Accept);
        }

        /// <summary>Verifies POST account/password-reset/confirm and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ResetConfirmationEncodesAllFourFieldsInTheForm()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK);
            var reset = new PasswordResetRequest
            {
                Email = "a+b@example.invalid",
                NewPasswordCredential = "test+&",
                ChallengeKey = "a/b=",
                ChallengeCode = 12345678
            };

            var result = await session.Client.Account.ConfirmPasswordResetAsync(reset);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/account/password-reset/confirm");
            Assert.Equal("application/x-www-form-urlencoded", request.MediaType);
            Assert.Equal("email=a%2Bb%40example.invalid&newPassword=test%2B%26&challengeKey=a%2Fb%3D&" +
                "challengeCode=12345678", request.Body);
        }

        /// <summary>Verifies POST account/profile and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ProfileUploadClearsIntroductionAndLeavesTheStreamOpen()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue","avatarId":"default"}
                """);
            using var stream = new MemoryStream(new byte[] { 0, 65, 66, 67 });
            stream.Position = 1;
            var update = new ProfileUpdate
            {
                Nickname = "Blue",
                Introduction = string.Empty,
                Avatar = new UploadFile("avatar.png", stream, "image/png")
            };

            var result = await session.Client.Account.UpdateProfileAsync(update);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/account/profile");
            Assert.Equal("multipart/form-data", request.MediaType);
            Assert.NotNull(request.Body);
            var parts = request.Body.Replace("\"", string.Empty, StringComparison.Ordinal);
            Assert.Equal("Blue", result.Value!.Nickname);
            Assert.True(stream.CanRead);
            Assert.Contains("name=nickname\r\n\r\nBlue", parts);
            Assert.Contains("name=introduction\r\n\r\n\r\n", parts);
            Assert.Contains("name=avatar; filename=avatar.png", parts);
            Assert.Contains("Content-Type: image/png", parts);
            Assert.Contains("\r\n\r\nABC\r\n", parts);
        }

        /// <summary>Verifies POST account/register and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task RegistrationIncludesChallengeAndTurnstileFields()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","nickname":"Blue","avatarId":"default"}
                """);
            var registration = new RegistrationRequest
            {
                Username = "demo",
                PasswordCredential = "sample+value",
                Email = "a+b@example.invalid",
                Nickname = "Test User",
                ChallengeKey = "a/b=",
                ChallengeCode = 12345678,
                TurnstileResponse = "synthetic&value"
            };

            var result = await session.Client.Account.RegisterAsync(registration);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/account/register");
            Assert.Equal("application/x-www-form-urlencoded", request.MediaType);
            Assert.Equal("username=demo&password=sample%2Bvalue&email=a%2Bb%40example.invalid&" +
                "nickname=Test+User&challengeKey=a%2Fb%3D&challengeCode=12345678&" +
                "cf-turnstile-response=synthetic%26value", request.Body);
            Assert.Equal("demo", result.Value!.Username);
        }

        /// <summary>Verifies POST challenge/email and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EmailChallengeUsesAFormAndDecodesNegotiatedJsonStrings()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "\"challenge+/\"");

            var result = await session.Client.Account.RequestEmailChallengeAsync("a+b@example.invalid");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/challenge/email");
            Assert.Equal("application/x-www-form-urlencoded", request.MediaType);
            Assert.Equal("email=a%2Bb%40example.invalid", request.Body);
            Assert.Equal("challenge+/", result.Value);
        }
    }
}
