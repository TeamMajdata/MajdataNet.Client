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
    /// <summary>Exercises incoming messages, direct messages and administrator announcements.</summary>
    public sealed class MessageTests
    {
        /// <summary>Verifies GET messages and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task InboxSupportsExclusiveCursorAndNullableReceipts()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"011111111111111111111111","kind":"private","senderId":"aaaaaaaaaaaaaaaaaaaaaaaa",
                "recipientId":"0123456789abcdef01234567","content":"hello","createdAt":"2026-12-22T16:00:00.123Z",
                "isRead":false,"isReadByRecipient":null}]
                """);

            var result = await session.Client.Messages.ListAsync(Samples.Id, 100);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/messages?before=0123456789abcdef01234567&limit=100");
            Assert.Null(request.Body);
            var incoming = Assert.Single(result.Value!);
            Assert.False(incoming.IsRead);
            Assert.Null(incoming.IsReadByRecipient);
        }

        /// <summary>Verifies POST messages/private/{recipientId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DirectMessageTrimsContentAndReadsTheReceipt()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Created, """
                {"id":"0123456789abcdef01234567","kind":"private","senderId":"aaaaaaaaaaaaaaaaaaaaaaaa",
                "recipientId":"0123456789abcdef01234567","content":"hello","createdAt":"2026-12-22T16:00:00.123Z",
                "isRead":true,"isReadByRecipient":false}
                """);

            var result = await session.Client.Messages.SendPrivateAsync(Samples.Id, "  hello  ");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/messages/private/0123456789abcdef01234567");
            request.AssertJson("""{"content":"hello"}""");
            Assert.Equal(MessageKind.Private, result.Value!.Kind);
            Assert.False(result.Value.IsReadByRecipient);
            Assert.Equal(Samples.Id, result.Value.RecipientId);
        }

        /// <summary>Verifies PUT messages/{messageId}/read and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task ReadReceiptUsesPutAndExpectsNoContent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.NoContent);

            var result = await session.Client.Messages.MarkReadAsync(Samples.Id);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/messages/0123456789abcdef01234567/read");
            Assert.Null(request.Body);
        }

        /// <summary>Verifies POST admin/messages/broadcast and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task BroadcastHasNoRecipientOrReceipt()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Created, """
                {"id":"0123456789abcdef01234567","kind":"broadcast","senderId":"aaaaaaaaaaaaaaaaaaaaaaaa","recipientId":null,
                "content":"hello","createdAt":"2026-12-22T16:00:00.123Z","isRead":true,"isReadByRecipient":null}
                """);

            var result = await session.Client.Admin.Messages.BroadcastAsync("hello");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/admin/messages/broadcast");
            request.AssertJson("""{"content":"hello"}""");
            Assert.Equal(MessageKind.Broadcast, result.Value!.Kind);
            Assert.Null(result.Value.RecipientId);
            Assert.Null(result.Value.IsReadByRecipient);
        }

        /// <summary>Verifies POST admin/messages/notifications/{recipientId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task NotificationTargetsExactlyOneUser()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.Created, """
                {"id":"0123456789abcdef01234567","kind":"notification","senderId":"aaaaaaaaaaaaaaaaaaaaaaaa",
                "recipientId":"0123456789abcdef01234567","content":"hello","createdAt":"2026-12-22T16:00:00.123Z",
                "isRead":true,"isReadByRecipient":false}
                """);

            var result = await session.Client.Admin.Messages.NotifyAsync(Samples.Id, "hello");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/admin/messages/notifications/0123456789abcdef01234567");
            request.AssertJson("""{"content":"hello"}""");
            Assert.Equal(MessageKind.Notification, result.Value!.Kind);
            Assert.Equal(Samples.Id, result.Value.RecipientId);
        }
    }
}
