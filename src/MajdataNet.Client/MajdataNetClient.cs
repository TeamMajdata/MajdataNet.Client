using MajdataNet.Client.Internal;
using System;
using System.Net.Http;

#nullable enable
namespace MajdataNet.Client
{
    /// <summary>Provides access to the MajdataNET APIs within one endpoint and session scope.</summary>
    /// <remarks>
    /// Create a separate cookie container for each independent account. Supplied HTTP clients remain owned by
    /// the caller. Disable automatic redirects on the session handler to retain file digests on the first response.
    /// </remarks>
    public sealed class MajdataNetClient : IDisposable
    {
        /// <summary>The ordinary request channel.</summary>
        private readonly ApiTransport _foreground;

        /// <summary>The channel for recommendation requests that may outlive a scene.</summary>
        private readonly ApiTransport _background;

        /// <summary>The anonymous download client when the caller did not supply one.</summary>
        private readonly HttpClient? _ownedDownloadClient;

        /// <summary>Gets the API root, including the deployment prefix and a trailing slash.</summary>
        public Uri ApiRoot { get; }

        /// <summary>Gets the server identity and connectivity operations.</summary>
        public ServerApi Server { get; }

        /// <summary>Gets the account and session operations.</summary>
        public AccountApi Account { get; }

        /// <summary>Gets settings document operations.</summary>
        public SettingsApi Settings { get; }

        /// <summary>Gets cabinet registration and delegated authorization operations.</summary>
        public MachineApi Machine { get; }

        /// <summary>Gets collection search and management operations.</summary>
        public CollectionsApi Collections { get; }

        /// <summary>Gets chart metadata, synchronization and management operations.</summary>
        public ChartsApi Charts { get; }

        /// <summary>Gets chart ownership transfer operations.</summary>
        public ChartTransfersApi ChartTransfers { get; }

        /// <summary>Gets chart coauthor operations.</summary>
        public CoauthorsApi Coauthors { get; }

        /// <summary>Gets the chart discussion and voting operations.</summary>
        public InteractionsApi Interactions { get; }

        /// <summary>Gets individual comment and account discussion operations.</summary>
        public CommentsApi Comments { get; }

        /// <summary>Gets the score submission and leaderboard operations.</summary>
        public ScoresApi Scores { get; }

        /// <summary>Gets score totals, rating and play history operations.</summary>
        public StatisticsApi Statistics { get; }

        /// <summary>Gets personal feed, related chart and impression operations.</summary>
        public RecommendationsApi Recommendations { get; }

        /// <summary>Gets resource URIs and streaming downloads.</summary>
        public FilesApi Files { get; }

        /// <summary>Gets event listing, publication and banner operations.</summary>
        public EventsApi Events { get; }

        /// <summary>Gets event organizer application operations.</summary>
        public EventApplicationsApi EventApplications { get; }

        /// <summary>Gets inbox and private message operations.</summary>
        public MessagesApi Messages { get; }

        /// <summary>Gets administrator operations.</summary>
        public AdminApi Admin { get; }

        /// <summary>Opens a session for a configured API root, with optional host-provided HTTP clients.</summary>
        /// <param name="apiRoot">Absolute HTTP or HTTPS API directory including any proxy prefix.</param>
        /// <param name="httpClient">Session-aware sender. If omitted, a private cookie handler is created.</param>
        /// <param name="backgroundHttpClient">Optional sender sharing the session cookies, with independent cancellation.</param>
        /// <param name="downloadHttpClient">Optional anonymous, cookie-free sender for redirected files. Disable its automatic redirects.</param>
        /// <exception cref="ArgumentNullException">The API root is null.</exception>
        /// <exception cref="ArgumentException">The root is not an absolute HTTP directory or contains credentials, query or fragment.</exception>
        public MajdataNetClient(Uri apiRoot, HttpClient? httpClient = null, HttpClient? backgroundHttpClient = null,
            HttpClient? downloadHttpClient = null)
        {
            if (apiRoot is null)
            {
                throw new ArgumentNullException(nameof(apiRoot));
            }
            if (!apiRoot.IsAbsoluteUri || (apiRoot.Scheme != Uri.UriSchemeHttps && apiRoot.Scheme != Uri.UriSchemeHttp)
                || apiRoot.UserInfo.Length != 0 || apiRoot.Query.Length != 0 || apiRoot.Fragment.Length != 0)
            {
                throw new ArgumentException("An absolute HTTP API directory without credentials, query or fragment is required.", nameof(apiRoot));
            }
            ApiRoot = apiRoot.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
                ? apiRoot
                : new Uri(apiRoot.AbsoluteUri + "/");
            _foreground = new ApiTransport(ApiRoot, httpClient);
            _background = backgroundHttpClient is null ? _foreground : new ApiTransport(ApiRoot, backgroundHttpClient);
            if (downloadHttpClient is null)
            {
                _ownedDownloadClient = new HttpClient(new HttpClientHandler
                {
                    AllowAutoRedirect = false,
                    UseCookies = false
                });
                downloadHttpClient = _ownedDownloadClient;
            }

            Server = new ServerApi(_foreground);
            Account = new AccountApi(_foreground);
            Settings = new SettingsApi(_foreground);
            Machine = new MachineApi(_foreground);
            Collections = new CollectionsApi(_foreground);
            Charts = new ChartsApi(_foreground);
            ChartTransfers = new ChartTransfersApi(_foreground);
            Coauthors = new CoauthorsApi(_foreground);
            Interactions = new InteractionsApi(_foreground);
            Comments = new CommentsApi(_foreground);
            Scores = new ScoresApi(_foreground);
            Statistics = new StatisticsApi(_foreground);
            Recommendations = new RecommendationsApi(_background);
            Files = new FilesApi(_foreground, downloadHttpClient);
            Events = new EventsApi(_foreground);
            EventApplications = new EventApplicationsApi(_foreground);
            Messages = new MessagesApi(_foreground);
            Admin = new AdminApi(_foreground);
        }

        /// <summary>Releases private senders without logging out or disposing externally supplied clients.</summary>
        public void Dispose()
        {
            _foreground.Dispose();
            if (!ReferenceEquals(_foreground, _background))
            {
                _background.Dispose();
            }
            _ownedDownloadClient?.Dispose();
        }
    }
}
