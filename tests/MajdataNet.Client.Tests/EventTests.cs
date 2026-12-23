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
    /// <summary>Exercises event listing, publication, image upload and download.</summary>
    public sealed class EventTests
    {
        /// <summary>Verifies GET event and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EventListingRepeatsStatusAndUsesNumericCategory()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                [{"id":"Winter-26","type":"eventTag","asset":"winter",
                "imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp","alt":"Banner","title":"Winter","category":2,
                "createDate":"2026-12-22T16:00:00.123Z","endDate":"2026-12-23T16:00:00.123Z","description":""}]
                """);
            var query = new EventQuery
            {
                Type = EventType.EventTag,
                Category = EventCategory.Major,
                Statuses = new[] { EventStatus.Upcoming, EventStatus.Ongoing }
            };

            var result = await session.Client.Events.ListAsync(query);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get,
                "/api3/api/event?type=eventTag&category=2&status=upcoming&status=ongoing");
            Assert.Null(request.Body);
            var item = Assert.Single(result.Value!);
            Assert.Equal(EventType.EventTag, item.Type);
            Assert.Equal(EventCategory.Major, item.Category);
            Assert.Equal(Samples.ImageKey, item.ImageKey);
        }

        /// <summary>Verifies GET event/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EventLookupReadsOffsetTimes()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"Winter-26","type":"eventTag","asset":"winter",
                "imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp","alt":"Banner","title":"Winter","category":2,
                "createDate":"2026-12-22T16:00:00.123Z","endDate":"2026-12-23T16:00:00.123Z","description":""}
                """);

            var result = await session.Client.Events.GetAsync("Winter-26");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/event/Winter-26");
            Assert.Null(request.Body);
            Assert.Equal("Winter-26", result.Value!.Id);
            Assert.Equal(Samples.Start.ToUnixTimeMilliseconds(), result.Value.CreateDate.ToUnixTimeMilliseconds());
            Assert.Equal(TimeSpan.Zero, result.Value.CreateDate.Offset);
        }

        /// <summary>Verifies POST event and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EventPublishingNormalizesToUtcMilliseconds()
        {
            using var session = new TestSession();
            var response = session.Api.Enqueue(HttpStatusCode.Created, """
                {"id":"Winter-26","type":"eventTag","asset":"winter",
                "imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp","alt":"Banner","title":"Winter","category":2,
                "createDate":"2026-12-22T16:00:00.123Z","endDate":"2026-12-23T16:00:00.123Z","description":""}
                """);
            response.Headers.Location = new Uri("/api/event/Winter-26", UriKind.Relative);

            var result = await session.Client.Events.CreateAsync(Samples.Event());

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.Created, result.StatusCode);
            Assert.Equal("/api/event/Winter-26", result.Location!.OriginalString);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/event");
            request.AssertJson("""
                {"id":"Winter-26","type":"eventTag","asset":"winter",
                "imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp","alt":"Banner","title":"Winter","category":2,
                "createDate":"2026-12-22T16:00:00.123Z","endDate":"2026-12-23T16:00:00.123Z","description":""}
                """);
            Assert.Equal("Winter", result.Value!.Title);
        }

        /// <summary>Verifies PUT event/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task EventReplacementOmitsAnUnspecifiedId()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """
                {"id":"Winter-26","type":"eventTag","asset":"winter",
                "imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp","alt":"Banner","title":"Winter","category":2,
                "createDate":"2026-12-22T16:00:00.123Z","endDate":"2026-12-23T16:00:00.123Z","description":""}
                """);

            var result = await session.Client.Events.ReplaceAsync("Winter-26", Samples.Event(null));

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Put, "/api3/api/event/Winter-26");
            request.AssertJson("""
                {"type":"eventTag","asset":"winter","imageKey":"EventImages/0123456789abcdef0123456789abcdef.webp",
                "alt":"Banner","title":"Winter","category":2,"createDate":"2026-12-22T16:00:00.123Z",
                "endDate":"2026-12-23T16:00:00.123Z","description":""}
                """);
            Assert.Equal("Winter-26", result.Value!.Id);
        }

        /// <summary>Verifies DELETE event/{eventId} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task DeletingAnEventReturnsTheServiceStatus()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"code\":114514,\"message\":\"Ok\"}");

            var result = await session.Client.Events.DeleteAsync("Winter-26");

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Delete, "/api3/api/event/Winter-26");
            Assert.Null(request.Body);
            Assert.Equal(ApiReturnCode.Success, result.Value!.Code);
        }

        /// <summary>Verifies POST eventimage and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task BannerUploadUsesImageFieldWithoutClosingTheSource()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "{\"imageKey\":\"EventImages/0123456789abcdef0123456789abcdef.webp\"}");
            using var source = new MemoryStream(new byte[] { 65, 66 });

            var result = await session.Client.Events.UploadImageAsync(new UploadFile("banner.jpg", source, "image/jpeg"));

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Post, "/api3/api/eventimage");
            Assert.Equal("multipart/form-data", request.MediaType);
            Assert.NotNull(request.Body);
            var parts = request.Body.Replace("\"", string.Empty, StringComparison.Ordinal);
            Assert.Equal(Samples.ImageKey, result.Value!.ImageKey);
            Assert.Contains("name=image; filename=banner.jpg", parts);
            Assert.Contains("Content-Type: image/jpeg", parts);
            Assert.True(source.CanRead);
        }

        /// <summary>Verifies GET eventimage/{**imageKey} and its response contract.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task BannerDownloadRetainsTheStorageDirectory()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, "banner", "image/webp");

            var result = await session.Client.Files.OpenEventImageAsync(Samples.ImageKey);

            Assert.True(result.IsSuccess);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            var request = session.Api.Single(HttpMethod.Get, "/api3/api/eventimage/EventImages/0123456789abcdef0123456789abcdef.webp");
            Assert.Null(request.Body);
            using var banner = result.Value!;
            Assert.Equal((int)'b', banner.Content.ReadByte());
        }
    }
}
