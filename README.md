# MajdataNet.Client

A standalone .NET Standard 2.1 client for MajdataNET. The SDK uses `HttpClient`, `CancellationToken` and System.Text.Json source generation in metadata mode. It has no Unity or backend project references.

## Getting started

Build and test from this repository with the .NET 10 SDK.

```sh
dotnet restore MajdataNet.Client.slnx
dotnet test MajdataNet.Client.slnx -c Release
dotnet pack src/MajdataNet.Client/MajdataNet.Client.csproj -c Release -o artifacts
```

Install the locally built package in a consumer, adding the absolute path of `artifacts` as a local NuGet source alongside nuget.org. Use the standard public NuGet feed for System.Text.Json and its dependencies. Alternatively, reference the SDK project directly.

The API root includes the complete directory up to and including `api/`. A missing trailing slash is normalized. The client preserves path prefixes such as `/api3/`. Use one long-lived client per independent session.

```csharp
using MajdataNet.Client;
using MajdataNet.Client.Models;
using System;
using System.Threading;

#nullable enable

using var client = new MajdataNetClient(new Uri("https://majdata.net/api3/api/"));
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var page = await client.Charts.ListAsync(new ChartListQuery { Page = 0 }, timeout.Token);
if (page.TryGetValue(out var charts))
{
    foreach (var chart in charts)
    {
        Console.WriteLine(chart.Title);
    }
}
else
{
    Console.WriteLine($"{page.StatusCode} {page.Error?.Kind} {page.Error?.Code}");
}
```

## Session and lifetime

The default session has a private cookie container. The handler stores and refreshes both account and cabinet cookies. Disposing the SDK releases its private HTTP clients without sending a logout request. Call `Account.LogoutAsync` to log out of the current account.

Hosts can pass `httpClient`, `backgroundHttpClient` and `downloadHttpClient` to the constructor. The SDK leaves those clients open. Share a cookie container between foreground and background clients for one account. Recommendation calls use the background channel if supplied. A dedicated anonymous download client must have no session cookies or default authorization headers. Disable automatic redirects on injected handlers if the SDK should follow file redirects and preserve the original digest.

`LoginRequest` takes the exact credential string expected by the account service, including any transformation already performed by the host. No plaintext conversion is performed. Optional email verification fields and remember-me are supported. A 403 with `ApiCodes.AlreadyLoggedIn` refers to the existing session. Confirm the identity through `GetProfileAsync` before using it. The service restricts cabinet registration by the host's User-Agent and may vary favorite collections by client. Configure the real product identity on the supplied HTTP clients.

For QR sign-in, register the cabinet, call `RequestAuthorizationAsync` and display its `Location`. Pass the unescaped `RequestId` to `CheckAuthorizationAsync`. HTTP 202 gives a successful value with `IsPending` set. HTTP 200 consumes the grant. A caller controls the polling interval, cancellation and revocation. Do not log login forms, cookies, authorization URLs or grants.

## Response and retry semantics

- `ApiResult<T>.TryGetValue` returns a decoded value only on success. Empty arrays are valid successes. Bodyless operations return `ApiResult`. Inspect `StatusCode`, `Location`, `RetryAfter` and `Error` as needed.
- `ApiError.Code` retains the original nullable number, including zero and unknown codes. `ApiCodes` names common values. HTTP failures can also carry a plain string or ASP.NET field errors in `ValidationErrors`.
- Invalid arguments throw locally. Caller cancellation propagates as `OperationCanceledException`. Timeouts, transport errors and invalid response formats have distinct error kinds. Losing the response to a write can set `OutcomeUnknown`. Cancellation cannot undo a request that reached the server.
- The SDK does not replay failed operations. A score submission can update history and play counters. Submit a level score with `Scores.SubmitAsync` using the 64-character lowercase level hash. A compatibility client can inspect `ScoresApi.IsLevelRouteUnsupported` and explicitly choose `SubmitLegacyAsync` with the chart hash and difficulty index. HTTP 404 with business code 40400 or legacy code 13 indicates a business rejection. Keep that error and do not submit again.
- `Charts.GetInfosAsync` deduplicates IDs before batching, limits concurrency and returns found entries in first-request order. The defaults are 500 IDs and four concurrent requests, configurable through `ChartBatchOptions`. A failed batch fails the aggregate. An empty input completes without HTTP and has a null status.
- Changes are queried in UTC at millisecond precision over `[from, to)`. An incomplete window needs a full refresh. Save the returned `To` only after applying a successful update. In resource changes, an absent key is unchanged and a null value removes the resource.
- Settings are raw JSON text up to 1 MiB. Pass the original document directly. The response to a save contains its Base64 representation. Feed pages start at zero and comment pages at one. The default recommendation source is `play-feed`.

## Files

The `Files.Get*Uri` helpers construct addresses without sending requests. The `Open*Async` methods stream the final response and support server redirects. Chart resource methods accept a byte range. A resume caller should check for HTTP 206 and examine `ContentRange` before appending data. The service's `hash` response header is SHA-256 in Base64. The chart resource metadata uses hexadecimal digests. The caller owns file verification, caching and persistence.

```csharp
var result = await client.Files.OpenTrackAsync(chartId, cancellationToken: cancellationToken);
if (result.TryGetValue(out var download))
{
    using (download)
    {
        await download.Content.CopyToAsync(destination, cancellationToken);
    }
}
```

## Operation map

The following paths are relative to the configured API root. Request and response models are in `MajdataNet.Client.Models`.

| HTTP method and path | Client member |
| --- | --- |
| `GET info` | `Server.GetInfoAsync` |
| `GET Ping` | `Server.PingAsync` |
| `POST account/Login` | `Account.LoginAsync` |
| `GET account/profile` | `Account.GetProfileAsync` |
| `GET account/scores` | `Account.GetScoresAsync` |
| `GET account/favorite/collection/list` | `Account.GetFavoritesAsync` |
| `POST account/logout` | `Account.LogoutAsync` |
| `GET account/recent` | `Account.GetRecentAsync` |
| `GET account/session` | `Account.GetSessionAsync` |
| `GET account/sessions` | `Account.GetSessionsAsync` |
| `POST account/password-reset/request` | `Account.RequestPasswordResetAsync` |
| `POST account/password-reset/confirm` | `Account.ConfirmPasswordResetAsync` |
| `POST account/profile` | `Account.UpdateProfileAsync` |
| `POST account/register` | `Account.RegisterAsync` |
| `POST account/favorite/collection/diff` | `Account.AddFavoritesAsync` |
| `DELETE account/favorite/collection/diff` | `Account.RemoveFavoritesAsync` |
| `POST challenge/email` | `Account.RequestEmailChallengeAsync` |
| `GET account/gamesetting` | `Settings.GetRawAsync` |
| `POST account/gamesetting` | `Settings.SaveRawAsync` |
| `POST machine/register` | `Machine.RegisterAsync` |
| `GET machine/info` | `Machine.GetInfoAsync` |
| `POST machine/auth/request` | `Machine.RequestAuthorizationAsync` |
| `GET machine/auth/check` | `Machine.CheckAuthorizationAsync` |
| `POST machine/auth/revoke` | `Machine.RevokeAuthorizationAsync` |
| `POST machine/unregister` | `Machine.UnregisterAsync` |
| `GET machine/auth/info` | `Machine.GetAuthorizationInfoAsync` |
| `POST machine/auth/permit` | `Machine.PermitAuthorizationAsync` |
| `GET collection/{collectionId}/hashlist` | `Collections.GetHashesAsync` |
| `GET collection/{collectionId}/songlist` | `Collections.GetSongsAsync` |
| `GET collection/list` | `Collections.ListAsync` |
| `POST collection/create` | `Collections.CreateAsync` |
| `POST collection/{collectionId}/destroy` | `Collections.DeleteAsync` |
| `PUT collection/{collectionId}/modify` | `Collections.UpdateAsync` |
| `GET maichart/list` | `Charts.ListAsync` |
| `GET maichart/changes` | `Charts.GetChangesAsync` |
| `POST maichart/info` | `Charts.GetInfosAsync` |
| `GET maichart/{chartId}/info` | `Charts.GetInfoAsync` |
| `GET maichart/hash-status` | `Charts.GetHashStatusAsync` |
| `GET maichart/{chartId}/radar` | `Charts.GetRadarAsync` |
| `GET maichart/{chartId}/summary` | `Charts.GetSummaryAsync` |
| `POST maichart/delete` | `Charts.DeleteAsync` |
| `POST maichart/upload` | `Charts.UploadAsync` |
| `PUT maichart/{chartId}/tags` | `Charts.ReplaceTagsAsync` |
| `PATCH maichart/{chartId}/tags` | `Charts.PatchTagsAsync` |
| `PUT maichart/{chartId}/publictags` | `Charts.ReplacePublicTagsAsync` |
| `PATCH maichart/{chartId}/publictags` | `Charts.PatchPublicTagsAsync` |
| `GET maichart/{chartId}/transfer` | `ChartTransfers.GetAsync` |
| `POST maichart/{chartId}/transfer` | `ChartTransfers.OfferAsync` |
| `GET maichart/{chartId}/transfer/search` | `ChartTransfers.SearchAsync` |
| `GET maichart/{chartId}/transfer/{eventId}` | `ChartTransfers.GetPreviewAsync` |
| `POST maichart/{chartId}/transfer/{eventId}/decision` | `ChartTransfers.DecideAsync` |
| `POST maichart/{chartId}/transfer/{eventId}/resend` | `ChartTransfers.ResendAsync` |
| `DELETE maichart/{chartId}/transfer/{eventId}` | `ChartTransfers.WithdrawAsync` |
| `GET maichart/{chartId}/coauthors` | `Coauthors.ListAsync` |
| `POST maichart/{chartId}/coauthors` | `Coauthors.InviteAsync` |
| `GET maichart/{chartId}/coauthors/search` | `Coauthors.SearchAsync` |
| `GET maichart/{chartId}/coauthors/{eventId}` | `Coauthors.GetPreviewAsync` |
| `POST maichart/{chartId}/coauthors/{eventId}/decision` | `Coauthors.DecideAsync` |
| `POST maichart/{chartId}/coauthors/{eventId}/resend` | `Coauthors.ResendAsync` |
| `DELETE maichart/{chartId}/coauthors/{eventId}` | `Coauthors.RemoveAsync` |
| `GET maichart/{chartId}/interactsum` | `Interactions.GetSummaryAsync` |
| `PUT maichart/{chartId}/vote` | `Interactions.SetVoteAsync` |
| `GET maichart/{chartId}/comments` | `Interactions.GetCommentsAsync` |
| `POST maichart/{chartId}/comments` | `Interactions.PostCommentAsync` |
| `GET maichart/{chartId}/interact` | `Interactions.GetLegacyAsync` |
| `POST maichart/{chartId}/interact` | `Interactions.PostLegacyAsync` |
| `DELETE maichart/{chartId}/interact` | `Interactions.DeleteLegacyAsync` |
| `POST maichart/interactsum` | `Interactions.GetSummariesAsync` |
| `GET comment/{commentId}` | `Comments.GetThreadAsync` |
| `PATCH comment/{commentId}` | `Comments.EditAsync` |
| `DELETE comment/{commentId}` | `Comments.DeleteAsync` |
| `PUT comment/{commentId}/vote` | `Comments.SetVoteAsync` |
| `GET account/comments` | `Comments.ListByUserAsync` |
| `GET maiscore/leaderboard/chart/by-id/{chartId}` | `Scores.GetLeaderboardAsync` |
| `POST maiscore/level/{levelHash}` | `Scores.SubmitAsync` |
| `POST maichart/{chartId}/score` | `Scores.SubmitLegacyAsync` |
| `GET maiscore/leaderboard/chart/by-level/{levelHash}` | `Scores.GetLevelLeaderboardAsync` |
| `POST maiscore/leaderboard/period` | `Scores.GetPeriodLeaderboardAsync` |
| `GET maiscore/sum/chart/by-author/{username}` | `Statistics.GetAuthorTotalsAsync` |
| `GET maiscore/rating/by-username/{username}` | `Statistics.GetRatingAsync` |
| `GET maiscore/sum/all` | `Statistics.GetTotalsAsync` |
| `GET maiscore/sum/chart/by-hash/{hash}` | `Statistics.GetChartTotalsByHashAsync` |
| `GET maiscore/sum/chart/by-id/{chartId}` | `Statistics.GetChartTotalsAsync` |
| `GET maiscore/sum/chart/by-uploader/{uploader}` | `Statistics.GetUploaderTotalsAsync` |
| `GET maiscore/sum/user/by-id/{userId}` | `Statistics.GetPlayerTotalAsync` |
| `GET maiscore/sum/user/by-username/{username}` | `Statistics.GetPlayerTotalByUsernameAsync` |
| `GET maiscore/history/heatmap` | `Statistics.GetHeatmapAsync` |
| `GET recommend/feed` | `Recommendations.GetFeedAsync` |
| `POST recommend/impressions` | `Recommendations.ReportImpressionsAsync` |
| `GET recommend/song` | `Recommendations.GetRelatedAsync` |
| `GET avatar/{avatarId}` | `Files.OpenAvatarAsync` |
| `GET maichart/{chartId}/chart` | `Files.OpenChartAsync` |
| `GET maichart/{chartId}/track` | `Files.OpenTrackAsync` |
| `GET maichart/{chartId}/image` | `Files.OpenImageAsync` |
| `GET maichart/{chartId}/video` | `Files.OpenVideoAsync` |
| `GET account/icon` | `Files.OpenAccountIconAsync` |
| `GET eventimage/{**imageKey}` | `Files.OpenEventImageAsync` |
| `GET event` | `Events.ListAsync` |
| `GET event/{eventId}` | `Events.GetAsync` |
| `POST event` | `Events.CreateAsync` |
| `PUT event/{eventId}` | `Events.ReplaceAsync` |
| `DELETE event/{eventId}` | `Events.DeleteAsync` |
| `POST eventimage` | `Events.UploadImageAsync` |
| `GET event/applications` | `EventApplications.ListAsync` |
| `GET event/applications/{applicationId}` | `EventApplications.GetAsync` |
| `POST event/applications` | `EventApplications.SubmitAsync` |
| `PUT event/applications/{applicationId}` | `EventApplications.ReplaceAsync` |
| `DELETE event/applications/{applicationId}` | `EventApplications.WithdrawAsync` |
| `GET messages` | `Messages.ListAsync` |
| `POST messages/private/{recipientId}` | `Messages.SendPrivateAsync` |
| `PUT messages/{messageId}/read` | `Messages.MarkReadAsync` |
| `GET admin/groups` | `Admin.Groups.ListAsync` |
| `GET admin/groups/{group}/members` | `Admin.Groups.ListMembersAsync` |
| `GET admin/users/{username}/groups` | `Admin.Groups.GetForUserAsync` |
| `PUT admin/users/{username}/groups/{group}` | `Admin.Groups.AddMemberAsync` |
| `DELETE admin/users/{username}/groups/{group}` | `Admin.Groups.RemoveMemberAsync` |
| `GET admin/users/{username}` | `Admin.Users.GetAsync` |
| `POST admin/users` | `Admin.Users.CreateAsync` |
| `PATCH admin/users/{username}` | `Admin.Users.UpdateAsync` |
| `PUT admin/users/{username}/ban` | `Admin.Users.BanAsync` |
| `DELETE admin/users/{username}/ban` | `Admin.Users.UnbanAsync` |
| `GET admin/event/applications` | `Admin.Applications.ListAsync` |
| `GET admin/event/applications/{applicationId}` | `Admin.Applications.GetAsync` |
| `POST admin/event/applications/{applicationId}/approve` | `Admin.Applications.ApproveAsync` |
| `POST admin/event/applications/{applicationId}/reject` | `Admin.Applications.RejectAsync` |
| `POST admin/messages/broadcast` | `Admin.Messages.BroadcastAsync` |
| `POST admin/messages/notifications/{recipientId}` | `Admin.Messages.NotifyAsync` |

## Unity

Compile the SDK outside Unity. The precompiled library already includes the generated JSON metadata. To collect the runtime dependencies, build the library with the following command.

```sh
dotnet build src/MajdataNet.Client/MajdataNet.Client.csproj -c Release -p:CopyLocalLockFileAssemblies=true -o artifacts/unity
```

Use a single copy of each compatible runtime assembly in the player. The SDK references System.Text.Json 10.0.16. Its .NET Standard dependency set includes System.Text.Encodings.Web, System.IO.Pipelines, Microsoft.Bcl.AsyncInterfaces and System.Runtime.CompilerServices.Unsafe. MajdataPlay already supplies Unsafe 6.1.2. Keep analyzers, .NET build output and test assemblies out of Unity's runtime plugin directory.

An isolated Unity 6000.3.17f1 macOS test with synthetic HTTP responses exercised all 31 operations in the Editor and in Mono Low and IL2CPP High players. Running the SDK in a Mono High player produced a `FieldAccessException` inside System.Text.Json. Use Mono Low for the current MajdataPlay macOS configuration. Retest changes to the stripping level and runtime DLL set on the target player.

## Tests and license

The test process disables the serializer's default reflection fallback. Most tests use in-memory HTTP handlers. One integration fixture hosts a transient HTTP server on the loopback interface to exercise multipart binding, cookie isolation, logout and anonymous redirects. Tests require no MajdataNET credentials, live service or database.

The project uses the GNU General Public License v3. Keep the corresponding source and notices with distributions. See [LICENSE](LICENSE).
