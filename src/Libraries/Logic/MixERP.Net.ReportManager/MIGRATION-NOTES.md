# MixERP.Net.ReportManager — Migration Notes (.NET Framework 4.5.1 → net10.0)

## Project
- Converted to SDK-style `Microsoft.NET.Sdk`, `net10.0`, `GenerateAssemblyInfo=false` (keeps `Properties/AssemblyInfo.cs`, v1.2.0.1), strong-name signing with `Mix Open Foundation.snk`.
- `FrameworkReference Microsoft.AspNetCore.App` (Common's `CommonConfiguration`/`PageUtility` live there).
- ProjectReference casing fixed for Linux: `MixERP.Net.Common/MixERP.Net.Common.csproj`, `MixERP.Net.DbFactory/MixERP.Net.DBFactory.csproj`.
- `packages.config` and `app.config` (Serilog bindingRedirect only) removed.

## Packages
| Legacy | New |
|---|---|
| Npgsql 2.2.3 | Npgsql 11.0.0 |
| Serilog 1.5.7 (+ Serilog.FullNetFx) | Serilog 4.4.1 (FullNetFx dropped — unused) |
| Newtonsoft.Json 6.0.4 | Newtonsoft.Json 13.0.4 |
| Microsoft.AspNet.WebApi.Client 5.2.3 (System.Net.Http.Formatting) | Microsoft.AspNet.WebApi.Client 6.0.0 |

## Code changes
- `Client.cs`
  - `FetchReports()`: one `private static readonly HttpClient` with per-request `HttpRequestMessage` headers (Accept = `Config.MediaType`, User-Agent = `Config.UserAgent`). `ReadAsAsync<dynamic>()` is now awaited (was `.Result`). Exception logging/swallow and `null` return preserved.
  - `GetContent()` (sync `WebClient.DownloadString`, SYSLIB0014) → `GetContentAsync()` on the shared HttpClient; `EnsureSuccessStatusCode()` mirrors WebClient throwing on non-2xx; `Console.WriteLine` kept; exceptions propagate as before.
  - A static HttpClient is used instead of `IHttpClientFactory` because this library has no DI composition root (same approach as MixERP.Net.Updater).
- `Serializer.cs`: `System.Web.Hosting.HostingEnvironment.MapPath(...)` → `CommonConfiguration.IsConfigured ? PageUtility.MapPath(container) : null`.
  - Deliberate decision: an empty/whitespace `ReportContainer` yields `null` (IsValid=false, nothing written) rather than mapping to the content root. Legacy `MapPath("")` threw; writing reports into the app root would be worse.
- `Repository.cs`: new `public static async Task DownloadAndInstallReportsAsync()` contains the original body (same order: fetch → per report: download, parse menu, serialize → `DataLayer.AddMenus`). The legacy `public static async void DownloadAndInstallReports()` is kept as a thin wrapper.
- `DataLayer.cs`, `ResourceHelper.cs`, `Config.cs`, `MenuParser.cs`, `Parser.cs`, `Report.cs`, `ReportMenu.cs`: unchanged.

## Host contract (FrontEnd Program.cs)
- Keep `CommonConfiguration.Configure(...)` so `PageUtility.MapPath` and config-file resolution work.
- Carry these appSettings into appsettings.json: `ReportAPIConfigFileLocation` (`/Resource/Configs/ReportApiConfiguration.config`), `ReportConfigFileLocation`, `DbServerConfigFileLocation`.
- Replace the `Application_Start` call `Repository.DownloadAndInstallReports();` with a `BackgroundService`/`IHostedService` that awaits `Repository.DownloadAndInstallReportsAsync()` after startup, wrapped in try/catch + logging so a GitHub outage does not crash the host.
