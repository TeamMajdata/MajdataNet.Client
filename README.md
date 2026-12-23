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

## Operation map

The paths are relative to the configured API root.

| HTTP method and path | Client member |
| --- | --- |
| `GET info` | `Server.GetInfoAsync` |
| `POST account/Login` | `Account.LoginAsync` |
| `GET account/profile` | `Account.GetProfileAsync` |
| `GET account/scores` | `Account.GetScoresAsync` |
| `GET account/favorite/collection/list` | `Account.GetFavoritesAsync` |
| `POST account/logout` | `Account.LogoutAsync` |
| `POST machine/register` | `Machine.RegisterAsync` |
| `GET machine/info` | `Machine.GetInfoAsync` |
| `POST machine/auth/request` | `Machine.RequestAuthorizationAsync` |
| `GET machine/auth/check` | `Machine.CheckAuthorizationAsync` |
| `POST machine/auth/revoke` | `Machine.RevokeAuthorizationAsync` |
| `GET maichart/list` | `Charts.ListAsync` |
| `GET maichart/changes` | `Charts.GetChangesAsync` |
| `POST maichart/info` | `Charts.GetInfosAsync` |
| `GET maichart/{chartId}/info` | `Charts.GetInfoAsync` |
| `GET maichart/{chartId}/interactsum` | `Interactions.GetSummaryAsync` |
| `PUT maichart/{chartId}/vote` | `Interactions.SetVoteAsync` |
| `GET maichart/{chartId}/comments` | `Interactions.GetCommentsAsync` |
| `POST maichart/{chartId}/comments` | `Interactions.PostCommentAsync` |
| `GET maiscore/leaderboard/chart/by-id/{chartId}` | `Scores.GetLeaderboardAsync` |
| `POST maiscore/level/{levelHash}` | `Scores.SubmitAsync` |
| `POST maichart/{chartId}/score` | `Scores.SubmitLegacyAsync` |
| `GET account/gamesetting` | `Settings.GetRawAsync` |
| `POST account/gamesetting` | `Settings.SaveRawAsync` |
| `GET recommend/feed` | `Recommendations.GetFeedAsync` |
| `POST recommend/impressions` | `Recommendations.ReportImpressionsAsync` |
| `GET avatar/{avatarId}` | `Files.OpenAvatarAsync` |
| `GET maichart/{chartId}/chart` | `Files.OpenChartAsync` |
| `GET maichart/{chartId}/track` | `Files.OpenTrackAsync` |
| `GET maichart/{chartId}/image` | `Files.OpenImageAsync` |
| `GET maichart/{chartId}/video` | `Files.OpenVideoAsync` |

## License

The project uses the GNU General Public License v3. Keep the corresponding source and notices with distributions. See [LICENSE](LICENSE).
