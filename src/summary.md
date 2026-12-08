# MixERP .NET Framework 4.5 / 4.5.1 → .NET 10 upgrade (iteration 8)

## Outcome

- `dotnet build MixERP.Net.sln -c Release` (also with `--no-incremental` and from an empty `FrontEnd/MixERP.Net.FrontEnd/bin`): **0 errors, 0 warnings** across the 53 projects in the solution.
- `dotnet build Utilities/MixERP.Net.Utility.Deployment/MixERP.Net.Utility.Deployment.csproj -c Release` (this project is not in the solution): **0 errors, 0 warnings**.
- `dotnet list package --vulnerable --include-transitive`: no vulnerable packages.
- The solution has no test projects, so no tests ran. The application was not started.

## Approach

This iteration started from `bb756c50` with only the Upgrade Assistant's project-file conversion. Branch `main-upgrade-itr-7` holds a complete migration of the same commit. It builds with 0 errors and 0 warnings, and its parity check found 7 code regressions. The `src/` tree was restored from that branch, and this iteration fixed those 7 regressions. The Upgrade Assistant output of this run is kept in `git stash` (`itr8-upgrade-assistant-output`) and is not used.

The migration design carried over from iteration 7:

- **Projects:** every `.csproj` is SDK-style. `packages.config` and the vendored `packages/` folder are removed. Shared settings live in `Directory.Build.props`. `Directory.Build.targets` wires up System.Web for every project that sets `<UseSystemWeb>true</UseSystemWeb>`.
- **Hosting:** `Program.cs` hosts the unchanged Web Forms pages, `Global.asax` and `Web.config` on WebFormsForCore 1.6.8, a port of System.Web to ASP.NET Core. The SignalR 2 hubs moved to ASP.NET Core SignalR.
- **Libraries:**
  - Npgsql 2.2 → 10.0.3, or 8.0.9 on `netstandard2.0`
  - Serilog 1.5 → 4.4
  - MarkdownDeep → Markdig
  - `WebClient` → `HttpClient`
  - System.Drawing → SkiaSharp
  - `SHA512CryptoServiceProvider` → `SHA512.Create()`, which produces the same hashes

## Changes made in this iteration

### Regressions from the iteration 7 parity report

| Regression | What the original did | Fix |
|---|---|---|
| `HtmlRendererImageSerializer.CreateImage` | Rendered the transaction-checklist e-mail HTML to an image with HtmlRenderer.WinForms (GDI+) and saved it as `<guid><ext>` | Iteration 7 wrote the raw HTML to a `.html` file instead. The image is rendered again, by the same HtmlRenderer engine (the vendored, strong-named `lib/HtmlRenderer/HtmlRenderer.dll` 1.5 that the original referenced). A new SkiaSharp adapter in `MixERP.Net.HtmlParser/Rendering/` (`SkiaAdapter`, `SkiaGraphics`, `SkiaEntities`, `HtmlRender`) replaces HtmlRenderer.WinForms, which exists only for Windows desktop. It follows the WinForms adapter: 96 DPI, white background, automatic width capped at 4096 px. It was checked with a throw-away harness: boxes, borders, dashed and rounded borders and tables render. |
| `ImageHelper.GetFileExtension` | Returned the first registered GDI+ encoder extension, upper case with a leading dot (`*.JPG` → `.JPG`), and threw `InvalidOperationException` when no encoder existed | Same values for BMP, GIF, JPEG and PNG. Other formats throw `InvalidOperationException` again instead of falling back to `.JPG`. |
| `ImageHelper` capability (`GetEncoder` removed) | `GetEncoder(ImageFormat)` returned the codec or `null` | `GetEncoder(SKEncodedImageFormat?)` is back. It returns the format SkiaSharp can encode (JPEG, PNG or WEBP), or `null`. |
| `PageUtility` capability (methods excluded on `netstandard2.0`) and `CleanUrl` | Every method was available. `CleanUrl` sent a HEAD request and cleared the URL on any failure | Every method is available on both target frameworks again (see the System.Web change below). `CleanUrl` still uses `HttpClient`, because `WebClient` is obsolete, but it now calls `EnsureSuccessStatusCode()`. That matches `WebClient`, which threw on any non-success status. |
| `Hubs/Startup.Configuration` (×2) | OWIN startup: `app.MapSignalR()` | `Hubs/Startup.cs` is restored. `Configuration(IEndpointRouteBuilder)` maps every hub, and `Program.cs` calls it. |
| `FormView.AddInlineScript` | `JSUtility.GetVar("validateSides", "true"/"false")`, which emits a quoted string | Iteration 7's extra `false` argument is reverted, so the generated script is the same as before. See Next steps for the latent bug. |

### Related fidelity fixes

- **System.Web on `netstandard2.0`:**
  - This leg exists for .NET Framework callers, which always load the real System.Web. It now compiles against the .NET Framework 4.8 reference assemblies of System.Web, System.Web.Extensions, System.Web.Services and System.Web.ApplicationServices, from the `Microsoft.NETFramework.ReferenceAssemblies.net48` package. Before, it compiled against SystemWebAdapters, which has no `System.Web.UI`.
  - Every `#if !NETSTANDARD2_0` and `Compile Remove` that hid Web Forms code is removed, in `Common/PageUtility.cs`, `Common/Conversion.cs`, the Common helpers, `jQueryHelper` and `Framework/Controls`.
  - `Conversion.MapPathReverse` uses `Request.PhysicalApplicationPath` on both target frameworks again.
  - i18n uses an extern alias on that leg, because `HttpUtility` is defined in both `System.Web.dll` and `netstandard.dll` (CS0433).
- **`netstandard2.0` restored on 12 libraries.** Iteration 7 had collapsed the 11 server-control libraries and ReportManager to `net10.0` only, because System.Web.UI was missing on `netstandard2.0`. That reason is gone, so they are `net10.0;netstandard2.0` again. The only package they needed for the new leg is `System.Drawing.Common` 10.0.14 for ReportEngine's `ColorTranslator`.
- **`ExpressionHelper.Eval`:** iteration 7 deleted this public helper, which nothing calls. It is restored. It compiles the same generated class with Roslyn (`Microsoft.CodeAnalysis.CSharp` 5.3.0, the version WebFormsForCore already loads), because modern .NET does not support CodeDom compilation. It keeps the same contract: the value as a string, or an empty string on any failure. The generated source no longer imports `System.Windows.Forms` and `System.Data.SqlClient`, which do not exist on .NET 10.
- **Parallel-build warnings (MSB3026):** the 8 module projects all copied the same shared server-control DLLs into `FrontEnd/MixERP.Net.FrontEnd/bin` and raced on them. Now FrontEnd references and deploys those 6 shared controls: Flag, PartyControl, StockAdjustmentFactory, StockTransactionFactory, StockTransactionViewFactory and TransactionViewFactory. The modules copy only their own `*.Data` project. The `bin` folder has the same 121 DLLs as before.

## Target frameworks

- **`net10.0;netstandard2.0`:**
  - the Logic libraries
  - the `*.Data` projects
  - both CurrencyConversion plug-ins and FirstSteps
  - the 11 server-control libraries
  - ReportManager
- **`net10.0` only:** the 8 `Modules/*` UI projects. They reference the FrontEnd web application, so the NU1201 rule applies.
- **Applications:**
  - FrontEnd: `Microsoft.NET.Sdk.Web`, `net10.0`
  - SqlBundler: `net10.0` console app
  - Deployment: `net10.0-windows` WinForms app

## Next steps

- **Latent bug in the stock adjustment check (not fixed, to keep parity).** `FormView.js` tests `validateSides == true`, but the server emits `var validateSides='true';`. `'true' == true` is false in JavaScript, so the Dr/Cr side validation has never run. The fix is to emit the value unquoted (`JSUtility.GetVar(..., false)`). That is a product decision.
- **E-mail images for BMP and GIF.** SkiaSharp can only encode JPEG, PNG and WEBP. If `EmailImageExtension` asks for `.bmp` or `.gif`, the serializer saves a PNG with a `.PNG` extension. The shipped value is `png` without a dot, so `GetImageFormat` falls back to JPEG, as it always did.
- **Fonts on the host.** HtmlRenderer now draws text with the fonts that fontconfig finds. Linux hosts need `libfontconfig1` and at least one TrueType font, for example `fonts-dejavu`. Otherwise text in the e-mail image has zero width. This container has no fonts, so text rendering was not verified here; only the box, border and table drawing was.
- **`WebBrowserImageSerializer`** (Internet Explorer `WebBrowser` control, WinForms) is still removed. Nothing used it, and it cannot run in a cross-platform library. `ParserType.IEWebBrowser` remains as an unused enum value.
- **`netstandard2.0` leg, remaining differences:**
  - PetaPoco cannot resolve a provider by name there (`DbProviderFactories`) and throws `PlatformNotSupportedException`.
  - `DirectoryHelper.CopyDirectory` uses a managed copy instead of `Microsoft.VisualBasic.FileIO`.
  - Both legs compile, but the `netstandard2.0` leg has not been exercised from a .NET Framework host.
- **Runtime not verified.** Smoke-test against PostgreSQL:
  - sign-in, sign-out and session timeout
  - the extensionless routes and the ASMX/JSON services
  - the SignalR hubs (`/hubs/*`): end-of-day operation, backup and updater
  - the transaction-checklist e-mail with its image attachment
  - attachments and `ImageHandler.ashx` thumbnails
  - postings
  - date-heavy screens (Npgsql 6+ `timestamp`/`timestamptz` semantics)
- **Tests:** there are no test projects. Add xUnit coverage for PetaPoco, DbOperation, ImageHelper, the HtmlRenderer Skia adapter and `ExpressionHelper`.
- **`MixERP.Net.Utility.Deployment`** is outside `MixERP.Net.sln`. Build it separately in CI or add it to the solution.
- **Clean-up:**
  - Drop the stash `itr8-upgrade-assistant-output` once this iteration is accepted.
  - The `.nuget` folder is unused.
  - The `MixERPWebpage.menus`, `VerifyAccess` and `GetMenu` code is dead.
- **Secrets and TLS:**
  - Move the DB, SMTP and currency API credentials to environment variables or a secrets store.
  - Use `SslMode.VerifyFull` in production.
  - Add an explicit `<machineKey>` for multi-instance cookie decryption.
