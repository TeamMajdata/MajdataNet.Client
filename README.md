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

## License

The project uses the GNU General Public License v3. Keep the corresponding source and notices with distributions. See [LICENSE](LICENSE).
