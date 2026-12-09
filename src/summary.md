# MixERP: .NET Framework 4.5/4.5.1 to .NET 10 migration (this cycle)

## Result

- All 54 projects in scope are SDK-style and build with **0 errors and 0 warnings**. The check was `dotnet build MixERP.Net.sln --no-incremental`, plus separate builds of `Utilities/MixERP.Net.Utility.Deployment` (it is not in `MixERP.Net.sln`) and `MixERP.Net.Utility.SqlBundler`.
- The solution has no test projects. `FrontEnd/.../Tests` holds JavaScript tests only.
- `src/Directory.Build.props` holds the shared settings: `LangVersion=latest`, `GenerateAssemblyInfo=false` (the hand-written `Properties/AssemblyInfo.cs` files are kept), and `EnableWindowsTargeting` so the Windows-only projects build on Linux.

## Target frameworks

| Projects | Target |
|---|---|
| Logic libraries, Data libraries, CurrencyAPI, FirstSteps, Server Controls (Data and Project) | `net10.0;netstandard2.0` |
| `MixERP.Net.HtmlParser` | `net10.0-windows;netstandard2.0`. Its HTML-to-image serializers use WinForms (`WebBrowser`, `HtmlRenderer.WinForms` 1.6.1), so they are compiled only in the Windows leg. |
| Module UI projects (`MixERP.Net.Core.Modules.*`, not the `.Data` ones) | `net10.0`. These are new SDK projects. They contain only ASP.NET Core controllers and hubs, and the only consumer is the host. |
| `MixERP.Net.FrontEnd` | `Microsoft.NET.Sdk.Web`, `net10.0` |
| `MixERP.Net.Utility.SqlBundler` | `net10.0` (Exe) |
| `MixERP.Net.Utility.Deployment` | `net10.0-windows` (WinForms installer) |

## Main changes

- **Paths:** I fixed the case-sensitive project paths for Linux: `MixERP.net.Common` became `MixERP.Net.Common`, `MixERP.Net.DbFactory.csproj` became `MixERP.Net.DBFactory.csproj`, and `MixERP.net.FrontEnd` became `MixERP.Net.FrontEnd`.

- **Packages:**
  - Npgsql 2.2 is now 10.0.4 on net10.0 and 8.0.9 on netstandard2.0. Npgsql 9 and later dropped netstandard2.0.
  - System.Configuration.ConfigurationManager, System.Runtime.Caching, System.Drawing.Common and System.CodeDom are on 10.0.16.
  - Microsoft.AspNetCore.SystemWebAdapters is 2.3.0.
  - Serilog 1.5 is now 4.4.2, with Serilog.AspNetCore and Serilog.Sinks.File in the host.
  - Newtonsoft.Json is 13.0.4.
  - MarkdownDeep is replaced by Markdig.Signed 1.6.0 (Markdown Extra corresponds to `UseAdvancedExtensions`).
  - The tool-added `Microsoft.AspNetCore.SystemWebAdapters.CoreServices` package is removed from the libraries (it is net8+ only) and is used only by the host.

- **Npgsql API changes:**
  - `NpgsqlException.Code` is now `PostgresException.SqlState`, and `ConstraintName` is read from `PostgresException`.
  - `NpgsqlError` is now `PostgresNotice`.
  - The connection-string keywords `UserName`, `SSL` and `SyncNotification` are gone: `UserName` became `Username`, and `SslMode.Prefer` is kept.
  - The two catch blocks that also handled connection failures still catch `NpgsqlException`: `IsServerAvailable` and the listener thread in `ListenNonQuery`.

- **PetaPoco:** It resolves the `"Npgsql"` provider to `NpgsqlFactory.Instance`. The `<DbProviderFactories>` section from Web.config no longer exists on .NET 10.

- **Configuration:**
  - Web.config `<appSettings>` moved to `appsettings.json` under `AppSettings`. Production values come from the old Web.Release transform; `appsettings.Development.json` carries the old debug values.
  - The libraries read these settings through the new `MixERP.Net.Framework.AppSettings`. It falls back to `ConfigurationManager` when the host has not initialized it, which is the case for the utilities.
  - The separate `Resource/Configs/*.config` files are still read with `ConfigurationManager.OpenMappedExeConfiguration`.
  - `Web.config`, its Debug/Release transforms, `Global.asax` and the OWIN `Hubs/Startup.cs` were removed. `Program.cs` replaces them.

- **Host (`Program.cs`):** It sets up the following.
  - The System.Web adapters, so `HttpContext.Current`, Session, `Server.MapPath` and `HostingEnvironment` keep working in the shared libraries.
  - Session with a 60-minute timeout.
  - Cookie authentication in place of Forms authentication. The identity name is still the global login id, and the cookie lifetime is 30 minutes with sliding expiration.
  - Limits of 1 GB for request bodies and multipart uploads.
  - SignalR hubs.
  - `Resources.js`, `FileUploadHanlder.ashx` and `ImageHandler.ashx` through `MapHttpHandler`.
  - The `Application_Start` work (logger, update check, `GlobalLogin.CreateTable`, report download) and `Application_Error` handling.
  - Folder rules that replace the sub-folder web.config files: `/db`, `/Backups` and `/Resource/Configs` return 403, and `/Modules` and `/Resource` require a signed-in user.
  - Static files served from the existing folders with an allow-list of web asset extensions, so `.config`, `.sql` and `.cs` files are never served.

- **Module and plugin loading:** ASP.NET used to load every assembly in bin\ at start-up. Checklist and currency-converter discovery relies on that (`AppDomain.GetAssemblies()`). The host now references the modules and plugins, and `PluginLoader` loads `MixERP.Net.*.dll` and registers the module controllers.

- **ASMX services:**
  - All 35 module and FrontEnd `*.asmx.cs` services, plus the AttachmentFactory `UploadService`, are now controllers derived from `ScriptServiceController`, which lives in `MixERP.Net.WebControls.Common/ScriptServices`.
  - Each one keeps its old URL (`…/X.asmx/Method`) and the ScriptService JSON contract: named JSON parameters converted with the invariant culture, and responses wrapped as `{"d": …}` with `\/Date()\/` dates.
  - Errors return HTTP 500 with a JSON body carrying `Message` and `ExceptionType`.
  - `System.Web.UI.WebControls.ListItem` results are replaced by an equivalent `ListItem` DTO (Text, Value, Selected, Enabled).
  - Sign-in issues the cookie through `Application/AuthenticationTicket`.

- **`JavaScriptSerializer`:** `Deserialize<dynamic>` is replaced by `JSONHelper.DeserializeUntyped`, which produces the same untyped shapes (dictionaries, `object[]`, and int/long/decimal numbers).

- **SignalR 2 hubs:** They are ported to ASP.NET Core SignalR at `/signalr/{baseHub,updateHub,dbHub,dayOperationHub}`. The dynamic `Clients.X.method(...)` calls became `SendAsync("method", ...)`.

- **Other code changes:**
  - `SHA512CryptoServiceProvider` is now `SHA512.Create()`, with the same hash output.
  - `WebClient` is replaced by `HttpClient`. The update download still reports progress and still rethrows on failure.
  - The CAS-based `FileSystemHelper.IsDirectoryWritable` is now a real write probe.
  - `DirectoryHelper.CopyDirectory` no longer uses `Microsoft.VisualBasic.FileIO`.
  - `Server.TransferRequest` to the error page is now a `Response.Redirect`.
  - `AppUsers.GetCurrent()` tolerates a missing `HttpContext` (start-up).
  - `REMOTE_ADDR` and `REMOTE_USER` server variables are replaced by `UserHostAddress` and `User.Identity.Name`.

- **Warnings:**
  - I added `[CLSCompliant(false)]` to members and controllers whose signatures use non-CLS types (Npgsql, ASP.NET Core).
  - PetaPoco is now marked `[assembly: CLSCompliant(true)]`, which clears the cascade of warnings in the generated entities.
  - System.Drawing members are annotated `[SupportedOSPlatform("windows")]`. On non-Windows hosts `ImageHandler.ashx` now sends the original image without resizing.

## Next steps

1. **ASP.NET Web Forms UI has no .NET 10 equivalent and still needs a rewrite** (KB 25/26, Razor Pages or Blazor). The rewrite covers:
   - 16 `.aspx` pages, 194 `.ascx` user controls and 4 master pages with their code-behind.
   - The FrontEnd `Base/` and `Controls/` classes and `Application/Routes.cs`.
   - The Web Forms server controls in `Libraries/Server Controls/Project/*`, about 200 source files.
   - The `System.Web.UI` helpers split into `*.WebForms.cs` (Common), plus `DropDownListHelper`, `GridViewHelper`, `HtmlControlHelper` and the Framework `Controls/MixERP*Base.cs` classes.

   These files are kept in place and listed in each project file as not compiled (`Compile Remove`, or `EnableDefaultCompileItems=false` with an explicit list of the helper files that are compiled). Until they are rewritten the site has no HTML pages: `/`, `SignIn.aspx`, `Dashboard`, `Site/RuntimeError.aspx` and so on all return 404. The script services, handlers and hubs do work. `/SignIn.aspx` is still the cookie login path.
2. Client scripts that use the SignalR 2 jQuery client (`$.connection`, `/signalr/hubs`) must move to `@microsoft/signalr` and the new hub URLs (KB 33). The ScriptManager and `Sys.WebForms` page-request references in the JS go away with the Web Forms rewrite.
3. Hub methods use `AppUsers.GetCurrentUserDB()` and so depend on `HttpContext.Current`. Verify this flows over WebSocket connections, or pass the catalog from `Context.User` / `GetHttpContext()`.
4. Session uses the adapters' JSON serializer with the registered keys `Challenge`, `FirstStepsPending` and `InvalidPasswordAttempts`. `MixERPException.Handle` also stores an exception object under `"ex"` for the (Web Forms) runtime error page. Re-model that key, or register it, when the error page is rewritten.
5. System.Drawing (`ImageHelper`, `Conversion.TryCastByteArray`) and `MixERP.Net.HtmlParser` are Windows-only. On Linux, port them to SkiaSharp or ImageSharp (KB 21). Report e-mail images depend on `HtmlRendererImageSerializer`, which exists only in the Windows build of HtmlParser.
6. `<globalization culture="auto" uiCulture="auto">` is not reproduced. The Web Forms base page set the culture per user. Add `UseRequestLocalization`, or set the culture from `AppUsers`, when the UI is rewritten.
7. Npgsql 2.2 to 8/10 has behavioral changes, such as `timestamp`/`timestamptz` handling (Npgsql 6+), stricter type mapping and the removed `SyncNotification`. Run the PostgreSQL functions against a real database. The DB configuration still enables SSL with `SslMode.Prefer`.
8. ASMX `DateTime` parameters are converted with the invariant culture, as the ASMX JSON handler did. Confirm the client date formats in non-US cultures.
9. `/Backups/*.backup` downloads, which IIS served through `StaticFileHandler`, are now blocked (403). Add an authorized download endpoint if they are still needed.
10. The `ExpressionHelper.Eval` CodeDom compiler compiles but throws `PlatformNotSupportedException` on .NET 10. It is not called anywhere in the repository. Remove it, or port it to Roslyn, if external callers exist.
11. There is no Dockerfile in the repository. For containers, add one based on `mcr.microsoft.com/dotnet/aspnet:10.0` (KB 19), keeping in mind the Windows-only items in item 5.
