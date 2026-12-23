using System;
using System.Net.Http;

#nullable enable
namespace MajdataNet.Client.Tests.Support
{
    /// <summary>Provides independent foreground, background and public download channels.</summary>
    internal sealed class TestSession : IDisposable
    {
        /// <summary>The first chart identity used by fixtures.</summary>
        public static Guid ChartId { get; } = Guid.Parse("11111111-1111-4111-8111-111111111111");

        /// <summary>The deployment directory, deliberately lacking a trailing slash.</summary>
        public static Uri ApiRoot { get; } = new("https://service.invalid/api3/api");

        /// <summary>Gets the foreground handler.</summary>
        public RecordingHandler Api { get; } = new();

        /// <summary>Gets the background handler.</summary>
        public RecordingHandler Background { get; } = new();

        /// <summary>Gets the public file handler.</summary>
        public RecordingHandler Downloads { get; } = new();

        /// <summary>Gets the foreground sender.</summary>
        public HttpClient Http { get; }

        /// <summary>Gets the background sender.</summary>
        public HttpClient BackgroundHttp { get; }

        /// <summary>Gets the public file sender.</summary>
        public HttpClient DownloadHttp { get; }

        /// <summary>Gets the client under test.</summary>
        public MajdataNetClient Client { get; }

        /// <summary>Constructs an isolated client using three stub HTTP handlers.</summary>
        public TestSession()
        {
            Http = new HttpClient(Api);
            Http.DefaultRequestHeaders.UserAgent.ParseAdd("TestHost/1.0");
            BackgroundHttp = new HttpClient(Background);
            DownloadHttp = new HttpClient(Downloads);
            Client = new MajdataNetClient(ApiRoot, Http, BackgroundHttp, DownloadHttp);
        }

        /// <summary>Closes all HTTP senders after the test.</summary>
        public void Dispose()
        {
            Client.Dispose();
            Http.Dispose();
            BackgroundHttp.Dispose();
            DownloadHttp.Dispose();
        }
    }
}
