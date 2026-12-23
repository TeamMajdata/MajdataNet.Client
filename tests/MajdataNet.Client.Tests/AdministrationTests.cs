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
    /// <summary>Checks administrative group, account and suspension operations.</summary>
    public sealed class AdministrationTests
    {
        /// <summary>Verifies GET admin/groups and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task GroupsAreStringsInServerOrder()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "[\"eventOrganizer\",\"administrator\"]");

            var result = await session.Client.Admin.Groups.ListAsync();

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/admin/groups");
            Assert.Null(request.Body);
            Assert.Equal(new[] { "eventOrganizer", "administrator" }, result.Value);
        }

        /// <summary>Verifies GET admin/groups/{group}/members and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task GroupListingIncludesInheritedMembership()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer","administrator"]}]
                """);

            var result = await session.Client.Admin.Groups.ListMembersAsync("eventOrganizer");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/admin/groups/eventOrganizer/members");
            Assert.Null(request.Body);
            Assert.Contains("administrator", Assert.Single(result.Value!).Groups);
        }

        /// <summary>Verifies GET admin/users/{username}/groups and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UserGroupLookupAcceptsNoGroups()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"id\":\"0123456789abcdef01234567\",\"username\":\"demo\",\"groups\":[]}");

            var result = await session.Client.Admin.Groups.GetForUserAsync("demo");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/admin/users/demo/groups");
            Assert.Null(request.Body);
            Assert.Empty(result.Value!.Groups);
        }

        /// <summary>Verifies PUT admin/users/{username}/groups/{group} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task GroupGrantUsesPutWithoutABody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer"]}
                """);

            var result = await session.Client.Admin.Groups.AddMemberAsync("demo", "eventOrganizer");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/admin/users/demo/groups/eventOrganizer");
            Assert.Null(request.Body);
            Assert.Equal("eventOrganizer", Assert.Single(result.Value!.Groups));
        }

        /// <summary>Verifies DELETE admin/users/{username}/groups/{group} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task GroupRemovalReadsTheEffectiveGroups()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"id\":\"0123456789abcdef01234567\",\"username\":\"demo\",\"groups\":[]}");

            var result = await session.Client.Admin.Groups.RemoveMemberAsync("demo", "eventOrganizer");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/admin/users/demo/groups/eventOrganizer");
            Assert.Null(request.Body);
            Assert.Empty(result.Value!.Groups);
        }

        /// <summary>Verifies GET admin/users/{username} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UserLookupAllowsPendingStateAndNoEmail()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer"],"nickname":"Blue",
                "joinDate":"2026-12-22T16:00:00.123Z","state":"pendingVerification","email":null,"introduction":null,
                "ban":null}
                """);

            var result = await session.Client.Admin.Users.GetAsync("demo");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/admin/users/demo");
            Assert.Null(request.Body);
            Assert.Equal(AccountState.PendingVerification, result.Value!.State);
            Assert.Null(result.Value.Email);
            Assert.Null(result.Value.Ban);
        }

        /// <summary>Verifies POST admin/users and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UserCreationSendsThePreparedCredentialAndOmitsNickname()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.Created, """
                {"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer"],"nickname":"Blue",
                "joinDate":"2026-12-22T16:00:00.123Z","state":"ok","email":null,"introduction":null,"ban":null}
                """);
            response.Headers.Location = new Uri("/api/admin/users/demo", UriKind.Relative);
            var create = new AdminCreateUser
            {
                Username = "demo",
                PasswordCredential = "synthetic",
                Email = "demo@example.invalid"
            };

            var result = await session.Client.Admin.Users.CreateAsync(create);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            Assert.Equal("/api/admin/users/demo", result.Location!.OriginalString);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/admin/users");
            request.AssertJson("""{"username":"demo","password":"synthetic","email":"demo@example.invalid"}""");
            Assert.Equal(AccountState.Ok, result.Value!.State);
        }

        /// <summary>Verifies PATCH admin/users/{username} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UserEditSupportsClearingAnIntroduction()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer"],"nickname":"Blue",
                "joinDate":"2026-12-22T16:00:00.123Z","state":"ok","email":null,"introduction":"","ban":null}
                """);
            var update = new AdminUserUpdate
            {
                Introduction = string.Empty,
                PasswordCredential = "replacement"
            };

            var result = await session.Client.Admin.Users.UpdateAsync("demo", update);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Patch, "/api3/api/admin/users/demo");
            request.AssertJson("""{"introduction":"","password":"replacement"}""");
            Assert.Equal(string.Empty, result.Value!.Introduction);
        }

        /// <summary>Verifies PUT admin/users/{username}/ban and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task SuspensionUsesServicePrecisionAndTrimsTheReason()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer"],"nickname":"Blue",
                "joinDate":"2026-12-22T16:00:00.123Z","state":"banned","email":null,"introduction":null,
                "ban":{"bannedAt":"2026-12-22T16:00:00.123Z","expiresAt":"2026-12-23T16:00:00.123Z",
                "bannedBy":"0123456789abcdef01234567","reason":"reason"}}
                """);

            var result = await session.Client.Admin.Users.BanAsync("demo", " reason ", Samples.Start.AddDays(1));

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/admin/users/demo/ban");
            request.AssertJson("""{"reason":"reason","expiresAt":"2026-12-23T16:00:00.123Z"}""");
            Assert.Equal(AccountState.Banned, result.Value!.State);
            Assert.Equal(Samples.Id, result.Value.Ban!.BannedBy);
            Assert.Equal(123, result.Value.Ban.ExpiresAt!.Value.Millisecond);
        }

        /// <summary>Verifies DELETE admin/users/{username}/ban and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task LiftingABanRequiresNoRequestBody()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"0123456789abcdef01234567","username":"demo","groups":["eventOrganizer"],"nickname":"Blue",
                "joinDate":"2026-12-22T16:00:00.123Z","state":"ok","email":null,"introduction":null,"ban":null}
                """);

            var result = await session.Client.Admin.Users.UnbanAsync("demo");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/admin/users/demo/ban");
            Assert.Null(request.Body);
            Assert.Equal(AccountState.Ok, result.Value!.State);
            Assert.Null(result.Value.Ban);
        }
    }
}
