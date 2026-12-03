# MixERP.Net.i18n — migration notes (.NET Framework 4.5.1 → net10.0)

## Host contract (MixERP.Net.FrontEnd `Program.cs`)
```csharp
builder.Services.AddMemoryCache();
// ...
var app = builder.Build();
MixERP.Net.i18n.I18nConfiguration.Configure(
    app.Configuration,
    app.Environment.ContentRootPath,
    app.Services.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>());
app.MapI18nResources();   // GET/HEAD /Resources.js (anonymous), replaces Web.config handler "JavascriptResources"
```
Until `Configure` is called, DB access throws
`InvalidOperationException("MixERP.Net.i18n: call I18nConfiguration.Configure(...) at startup")`
and `/Resources.js` is not served. The resource cache falls back to a private `MemoryCache` if no
`IMemoryCache` was supplied.

## appsettings.json keys (former Web.config `<appSettings>`)
Read as top-level keys or under an `AppSettings` section:
- `SupressMissingResourceException` — Development `false`; Release/Production `true` (Web.Release.config).
  Missing key now means `false` (the legacy code threw a NullReferenceException during type initialization).
- `DbServerConfigFileLocation` — `/Resource/Configs/DbServer.config`, resolved against the content root
  (`~`, leading `/` stripped). The external file keeps the legacy `<configuration><appSettings><add key value/>` format.

Remove the `JavascriptResources` `<handlers>` entry when Web.config is retired.

## Npgsql 2.2.3 → 11.0.0
- `UserName` → `Username`.
- `SyncNotification` removed (no equivalent in Npgsql 3+).
- `SSL = true` removed; `SslMode = SslMode.Prefer` is kept, so SSL is still attempted.

## ResourcesHandler
- `IHttpHandler.ProcessRequest` → `ProcessRequestAsync(HttpContext)`, mapped by `MapI18nResources()`.
- `Cache-Control: public, max-age=86400` is still sent. The `...FromFileDependencies` calls had no file
  dependencies, so they never emitted headers.
- Script output is unchanged (it still uses `System.Web.HttpUtility.JavaScriptStringEncode`, which ships in net10.0).

## ResourceManager
`GetFallBackResource` (previously threw `NotImplementedException` and was never called) now contains the
parent-culture → invariant fallback that used to be inline. The lookup order is unchanged.

## T4 / design-time
`Resources.tt`, `Generator.ttinclude` and `Processor.ttinclude` are kept as `<None>` items. You can only regenerate
them in Visual Studio on Windows (EnvDTE, plus Npgsql loaded from the legacy FrontEnd `bin`). `Resources.cs` is not changed.
`Processor.ttinclude` contains a hard-coded development DB password that was already in the repo. It is not used at runtime, but you should rotate it or remove it.

## Globalization
Do not set `InvariantGlobalization=true` in the host. `CurrentCulture` needs ICU culture data.
