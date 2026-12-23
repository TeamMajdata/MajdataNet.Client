using MajdataNet.Client.Models;
using MajdataNet.Client.Tests.Support;
using System;
using System.IO;
using System.IO.Pipelines;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

#nullable enable
namespace MajdataNet.Client.Tests
{
    /// <summary>Verifies stream ownership, cancellation and multipart validation.</summary>
    public sealed class UploadTests
    {
        /// <summary>Rejects invalid filenames before constructing a multipart part.</summary>
        /// <param name="name">The proposed filename.</param>
        [Theory]
        [InlineData("")]
        [InlineData(".")]
        [InlineData("..")]
        [InlineData("path/name")]
        [InlineData("path\\name")]
        [InlineData("a\"b")]
        [InlineData("line\r\nbreak")]
        [InlineData("file\0name")]
        public void FilenameCannotChangeTheMultipartHeadersOrDirectory(string name)
        {
            using var stream = new MemoryStream();
            Assert.Throws<ArgumentException>(() => new UploadFile(name, stream));
        }

        /// <summary>Rejects closed or missing streams and malformed media types.</summary>
        [Fact]
        public void UploadRequiresReadableStreamAndMediaType()
        {
            using var open = new MemoryStream();
            var closed = new MemoryStream();
            closed.Dispose();
            Assert.Throws<ArgumentException>(() => new UploadFile("avatar.png", closed));
            Assert.Throws<ArgumentException>(() => new UploadFile("avatar.png", null!));
            Assert.Throws<ArgumentException>(() => new UploadFile("avatar.png", open, "invalid media type"));
        }

        /// <summary>Rejects chart upload filenames that the service cannot associate with a file role.</summary>
        [Fact]
        public void ChartFileRolesRequireRecognizedWireNames()
        {
            using var source = new MemoryStream();
            var chart = new UploadFile("maidata.txt", source);
            var cover = new UploadFile("bg.jpg", source);
            var music = new UploadFile("track.mp3", source);
            var unknown = new UploadFile("other", source);
            Assert.Throws<ArgumentException>(() => new ChartUpload(unknown, cover, music));
            Assert.Throws<ArgumentException>(() => new ChartUpload(chart, unknown, music));
            Assert.Throws<ArgumentException>(() => new ChartUpload(chart, cover, unknown));
            Assert.Throws<ArgumentException>(() => new ChartUpload(chart, cover, music, unknown));
            Assert.Equal("bg.mp4", new ChartUpload(chart, cover, music, new UploadFile("bg.mp4", source)).Video!.FileName);
        }

        /// <summary>Cancels a blocked streaming upload and checks that the caller can still use the source.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task CancellationStopsCopyingWithoutTakingOwnership()
        {
            using var session = new TestSession();
            var pipe = new Pipe();
            using var source = pipe.Reader.AsStream();
            using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var upload = session.Client.Events.UploadImageAsync(new UploadFile("cover.png", source), cancellation.Token);
            Assert.False(upload.IsCompleted);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => upload);
            Assert.True(source.CanRead);
            await pipe.Writer.WriteAsync(new byte[] { 67 });
            await pipe.Writer.CompleteAsync();
            Assert.Equal(67, source.ReadByte());
            Assert.Empty(session.Api.Requests);
        }

        /// <summary>Propagates an upload size failure without disposing or replaying the input.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task UploadFailurePreservesTheServiceCodeAndStream()
        {
            using var session = new TestSession();
            using var source = new MemoryStream(new byte[] { 1, 2, 3 });
            session.Api.Enqueue(HttpStatusCode.RequestEntityTooLarge, """{"code":41300,"message":"too large"}""");
            var result = await session.Client.Events.UploadImageAsync(new UploadFile("image.webp", source));
            Assert.Equal(ApiReturnCode.PayloadTooLarge, result.Error!.Code);
            Assert.False(result.Error.OutcomeUnknown);
            Assert.True(source.CanRead);
            Assert.Single(session.Api.Requests);
        }

        /// <summary>Preserves omitted optional profile fields when changing only the nickname.</summary>
        /// <returns>The completed assertion task.</returns>
        [Fact]
        public async Task OmittedProfileFieldsAreAbsent()
        {
            using var session = new TestSession();
            session.Api.Enqueue(HttpStatusCode.OK, """{"username":"demo","nickname":"Blue"}""");
            var result = await session.Client.Account.UpdateProfileAsync(new ProfileUpdate { Nickname = "Blue" });
            Assert.Equal("Blue", result.Value!.Nickname);
            var form = Assert.Single(session.Api.Requests).Body;
            Assert.Contains("nickname", form);
            Assert.DoesNotContain("introduction", form);
            Assert.DoesNotContain("avatar", form);
        }
    }
}
