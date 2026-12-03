# MixERP.Net.Updater — migration notes (.NET Framework 4.5.1 → net10.0)

## Packages
- MarkdownDeep.NET-Signed 1.5 → Markdig 1.6.0 with the Markdown Extra subset (pipe tables, footnotes, definition
  lists, abbreviations, generic `{#id .class}` attributes; fenced code is core). Raw HTML still passes through,
  matching the legacy `SafeMode = false`. Rendered HTML may differ cosmetically from MarkdownDeep. A null release body now renders as an empty string.
- Microsoft.AspNet.WebApi.Client 5.2.3 → 6.0.0 (`ReadAsAsync<dynamic>` still Newtonsoft-based).
- Newtonsoft.Json 6.0.4 → 13.0.4. Npgsql 2.2.3 → 11.0.0 (Mono.Security dropped — Npgsql 2 dependency only).
- packages.config and app.config (Newtonsoft binding redirect only) removed.

## Code changes
- `Config.IsDevelopmentMode()` reads the `IsIDE` setting through the new `UpdaterConfiguration` seam
  (replaces `ConfigurationManager.AppSettings`).
- `Config.ApplicationPath` uses `PageUtility.MapPath("~")` (content root) instead of `HostingEnvironment.MapPath`;
  returns null when Common is not configured (legacy returned null outside a hosted app).
- `UpdateInstaller.GetFakeDownloadUrl()` uses `HttpContextProvider.Current` (ASP.NET Core request):
  `Scheme + "://" + Host + (PathBase or "/") + "update.zip"` — the legacy concatenation is preserved verbatim.
- `DownloadUpdate` uses a shared static `HttpClient` streaming download instead of `WebClient`; same progress
  messages (downloading-from, percent, success / error message), 64 KB reads (legacy rate), 300 s idle timeout,
  partial file removed on failure, and download errors still propagate from `Run()`.
- `Releases.GetReleases()` uses a shared static `HttpClient` with per-request Accept / User-Agent headers.

## Host wiring required (FrontEnd `Program.cs`)
- Call `MixERP.Net.Updater.UpdaterConfiguration.Configure(builder.Configuration);` at startup, alongside the existing
  `CommonConfiguration.Configure(...)` and `HttpContextProvider.Configure(...)` calls.
- Carry the Web.config appSettings `IsIDE` (true in Web.config, false in the Release transform) and
  `UpdaterConfigFileLocation` into appsettings.json (top level or under an `AppSettings` section).

## Security
- `Resource/Configs/Updater.config` `ApiUrl` contains a GitHub `client_secret`. Move it to user-secrets or an
  environment variable; do NOT copy it into appsettings.json.

## Product risk
- The updater downloads upstream MixERP GitHub releases (.NET Framework WebForms builds) and replaces the content
  root with them. On the net10.0 host, decide whether to disable the self-update feature or point `ApiUrl` /
  `UpdateKeyword` at net10 release artifacts.
