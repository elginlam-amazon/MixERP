# MixERP.Net.Common — migration notes (.NET Framework 4.5.1 → net10.0)

Baseline: `990e2d466edd2b355e249954295e974adab81ca2`

## Host contract (FrontEnd `Program.cs`)

```csharp
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();                       // InvalidPasswordAttempts / SessionHelper
builder.Services.AddScoped<ClientPageRegistry>();    // RegisterJavascript / AddMeta / AddJSReference / date picker

var app = builder.Build();

HttpContextProvider.Configure(app.Services.GetRequiredService<IHttpContextAccessor>()); // MixERP.Net.Framework
CommonConfiguration.Configure(app.Configuration, app.Environment.ContentRootPath);     // MixERP.Net.Common
// or, under a virtual directory: CommonConfiguration.Configure(app.Configuration, app.Environment.ContentRootPath, "/erp");

app.UseSession();
app.MapCommonEmbeddedScripts();   // GET /_mixerp/scripts/{assembly}/{**resource} (replaces WebResource.axd)
```

* Accessing configuration before `CommonConfiguration.Configure` throws
  `InvalidOperationException("MixERP.Net.Common: call CommonConfiguration.Configure(...) at startup")`.
* Request context comes from `MixERP.Net.Framework.Http.HttpContextProvider.Current` (no second accessor seam).
* Layouts render `ClientPageRegistry.RenderHead()` inside `<HeadContent>` and `RenderScripts()` at the end of the
  body (static SSR). Interactive components call `await registry.FlushAsync(JS)` in `OnAfterRenderAsync`;
  each script executes once.
* **CSP:** `FlushAsync` uses JS interop `eval` to append the registered markup as a DOM fragment, so a
  Content-Security-Policy must allow `'unsafe-eval'` (and inline scripts, as the WebForms
  `RegisterStartupScript` output already required). Never put unencoded user input in registered scripts.
* Do not set `InvariantGlobalization=true` in the host: `Conversion.GetLocalDateTime*` relies on
  `TimeZoneInfo.FindSystemTimeZoneById` with Windows zone ids, which .NET converts to IANA ids on Linux through
  ICU. On Linux, `zone.DisplayName` text can differ from Windows.

## appsettings.json keys (moved from Web.config `<appSettings>`)

Top-level keys, or keys under an `AppSettings` section. Both forms are read.

| Key | Example |
|-----|---------|
| `MaxInvalidPasswordAttempts` | `10` |
| `ResourceDirectory` | `/Resource` |
| `DbServerConfigFileLocation` | `~/Resource/Configs/DbServer.config` |
| `ParameterConfigFileLocation` | `~/Resource/Configs/Parameters.config` |
| `ReportConfigFileLocation` | `~/Resource/Configs/ReportConfig.config` |
| `StockTransactionFactoryConfigFileLocation` | `~/Resource/Configs/StockTransactionFactory.config` |
| `TransactionChecklistConfigFileLocation` | `~/Resource/Configs/TransactionChecklist.config` |
| `UpdaterConfigFileLocation` | `~/Resource/Configs/Updater.config` |

The external `/Resource/Configs/*.config` files keep their legacy
`<configuration><appSettings><add key value/>` format. `ConfigurationHelper` reads and writes them with
`System.Xml.Linq`:
* Keys match case-insensitively and the last duplicate wins (AppSettingsSection semantics).
* Writes update existing keys only and never create them.
* A missing file or key reads as `string.Empty`.

Virtual paths (`~/x`, `/x`) are mapped against the content root (this replaces `HostingEnvironment.MapPath`).
A rooted virtual path that starts with the application path base (`/erp/Resource/x` for an application at
`/erp`) has the path base stripped first. The path base comes from the request's `PathBase`, or from the value
passed to `CommonConfiguration.Configure(configuration, contentRoot, pathBase)`.

## Public API changes (old → new) — consumers must adapt in their own migration steps

Namespaces, type names and method names are unchanged unless listed.

| Member | Old signature | New signature |
|--------|---------------|---------------|
| `PageUtility.AddMeta` | `(Page, string, string)` | `(ClientPageRegistry, string, string)` — null registry falls back to the request-scoped one |
| `PageUtility.CheckInvalidAttempts` | `void (Page)` | `bool (HttpContext context, NavigationManager navigation = null)` — redirects with `NavigateTo(url, forceLoad:true)` when a NavigationManager is supplied, else `Response.Redirect`. **Returns true when it redirected: the caller must `return` immediately**, because an ASP.NET Core redirect does not end the request the way WebForms `Response.Redirect` did. Logs an error when no session is available. |
| `PageUtility.InvalidPasswordAttempts` | `(HttpSessionState, int)` | `(ISession, int)` |
| `PageUtility.FindControlIterative` | `(Control, string)` | `FindControlIterative<T>(T root, string id, Func<T,string> idSelector, Func<T,IEnumerable<T>> childrenSelector)` (same depth-first algorithm; no callers today) |
| `PageUtility.GetCurrentPageUrl` | `(Page)` | `(HttpContext)` (`PathBase + Path`) and `(NavigationManager)` overload |
| `PageUtility.IsLocalUrl` | `(Uri, Page)` | `(Uri, HttpContext)` |
| `PageUtility.IsLocalhost` | `(Page)` | `(HttpContext)` — remote is loopback or equals local address (`Request.IsLocal`) |
| `PageUtility.RefreshPage` | `void (Page)` | `bool (HttpContext)` (true = redirected; stop processing) and `void (NavigationManager)` overload |
| `PageUtility.RegisterJavascript` | `(string, string, Page, bool)` | `(string, string, ClientPageRegistry, bool)` — still throws `InvalidOperationException(Warnings.CouldNotRegisterJavascript)` when no registry is available |
| `PageUtility.ResolveAbsoluteUrl` | `(Page, string)` | `(HttpContext, string)` |
| `jQueryUI.AddjQueryUIDatePicker` | `(Page, string, DateTime?, DateTime?)` | `(ClientPageRegistry, string, DateTime?, DateTime?)` |
| `JSUtility.AddJSReference` | `(Page, string, string, Type)` | `(ClientPageRegistry, string, string, Type)`; new `GetEmbeddedScriptUrl(resourceName, type)` |
| `HtmlControlHelper.*` builders (20) | return `HtmlGenericControl` | return `Microsoft.AspNetCore.Mvc.Rendering.TagBuilder`; render it with `(MarkupString)tag.ToMarkupString()` |
| `HtmlControlHelper.AddListItem` | `(HtmlGenericControl, string, object)` | `(TagBuilder, string, object)` |
| `GridViewHelper.AddDataBoundControl` | `(GridView, ...)` | `(ICollection<GridColumn>, ...)` — new `Models.GridColumn` with `FormatValue(object)` |
| `GridViewHelper.GridViewSelectTemplate` | `ITemplate` | exposes `RenderFragment Template` and converts implicitly to `RenderFragment` |
| `DropDownListHelper.SetSelectedValue` | `(ListControl, string)` | `(IList<SelectListItem>, string)` |
| `Conversion.TryCastUnit` | returns `WebControls.Unit` | returns new `Models.Unit` struct (`Parse`, `ToString()` → `100px`/`50%`) |
| `Conversion.ConvertImageToByteArray` | `(System.Drawing.Image, ImageFormat)` | `(SkiaSharp.SKBitmap, SKEncodedImageFormat)` |
| `Conversion.TryCastByteArray` | `(System.Drawing.Image)` | `(SKBitmap)` (JPEG, quality 75) |
| `ImageHelper.GetEncoder` | `(ImageFormat) → ImageCodecInfo` | `(SKEncodedImageFormat) → Models.ImageEncoder` (BMP, GIF, JPEG, PNG, WEBP; null for formats without an encoder, e.g. ICO) |
| `ImageHelper.GetFileExtension` | `(ImageFormat)` | `(SKEncodedImageFormat)` (`.BMP`, `.JPG`, `.PNG`, `.GIF`, ...) |
| `ImageHelper.GetImageFormat` | returns `ImageFormat` | returns `SKEncodedImageFormat` |
| `ImageHelper.GetResizedImage` | `(System.Drawing.Image, int, int)` | `(SKBitmap, int, int)` — same scaling, centering and portrait top/4 algorithm, bicubic (Mitchell) sampling, transparent canvas, JPEG output |
| `SessionHelper.AddSessionKey/GetSessionKey` | object values | values stored as JSON text in `ISession`. `GetSessionKey` returns the deserialized value: strings unquoted, numbers, booleans, or a `JToken` for objects. `SetInt32` entries read as their number. New `GetSessionKey<T>` returns a typed value. |

New public types: `CommonConfiguration`, `ClientPageRegistry`, `CommonEndpoints`, `Models.Unit`/`UnitType`,
`Models.GridColumn`, `Models.ImageEncoder`.

### Known consumers to adapt
* **FrontEnd**: `User.asmx.cs` (InvalidPasswordAttempts), `SignIn.aspx.cs` (CheckInvalidAttempts),
  `Update.aspx.cs`/`MixERPUserControl.cs` (IsLocalhost), `ImageHandler.ashx.cs` (GetResizedImage → load with
  `SKBitmap.Decode`), MixERPMasterPage (RegisterJavascript).
* **HtmlParser** (`net10.0-windows`, System.Drawing): `GetEncoder`/`GetFileExtension` now take
  `SKEncodedImageFormat`. HtmlParser must map the format (or save through `ImageEncoder`) in its own step.
  **TransactionChecklist** `EmailHelper` passes `ImageHelper.GetImageFormat(...)` into that serializer.
* Updater, AttachmentFactory, ReportEngine, ScrudFactory, StockTransactionFactory, WebControls.*: the signatures
  in the table above.

## Behaviour notes / deliberate decisions

* **Imaging library: SkiaSharp 4.159.0 (MIT), not ImageSharp.**
  * `SixLabors.ImageSharp` 3.1.x (the last version that builds without a license key) has unpatched
    high-severity advisories: GHSA-jjfr-hcj7-qf5w, GHSA-v76p-62qx-wwq2 and GHSA-wmxv-xphr-5c9g, including
    TIFF heap out-of-bounds writes. That matters because the BackOffice image handler decodes uploaded files.
  * The patched 3.2/4.x versions fail Release builds without a commercial Six Labors license key.
  * `SkiaSharp.NativeAssets.Linux.NoDependencies` ships the Linux native library.
  * BMP (32-bit BI_RGB) and GIF (single-frame GIF89a with LZW compression) are encoded by `ImageEncoder`. GIF
    uses an exact palette for up to 255 colours, otherwise the 216-colour web-safe palette, plus a transparent
    index. PNG, JPEG and WEBP are encoded by Skia.
* `Conversion.HashSha512Hex` uses `SHA512.HashData` and produces byte-identical lowercase hex. Sanity check:
  `HashSha512Hex("ab","c")` = SHA-512("abc") =
  `ddaf35a193617abacc417349ae20413112e6fa4e89a97ea20a9eeee64b55d39a2192992a274fc1a836ba3c23a3feebbd454d4423643ce80e2a9ac94fa54ca49f`
  (verified during the migration).
* `ExpressionHelper.Eval` now compiles with Roslyn and loads the result in a collectible `AssemblyLoadContext`.
  * The generated source imports `System`, `System.Xml` and `System.Data` only. `System.Data.SqlClient`,
    `System.Windows.Forms` and `System.Drawing` are not available cross-platform.
  * It has no callers today. **Security:** it executes arbitrary code with full trust, as the original did;
    never pass untrusted input.
* `FileSystemHelper.IsDirectoryWritable`: Code Access Security does not exist on .NET, so it maps the virtual
  path and performs a real write probe (create + delete a temp file). This is stricter than the original:
  under full trust the CAS check effectively always returned true.
* `PageUtility.GetBrowser()` (private) logs the `User-Agent` header. ASP.NET Core has no
  `HttpBrowserCapabilities`. The `{Browser}` log property name is unchanged.
* `PageUtility.CleanUrl`: a HEAD request through a shared `HttpClient` replaces the HEAD-only `WebClient`.
  A non-success status or a network error returns `string.Empty`, which is what the WebClient `WebException`
  mapped to.
* `PathHelper.NormalizePhysicalPath` keeps the exact legacy behaviour on Windows. On Unix it converts `\` to
  `/` and keeps absolute roots, so `PageUtility.MapPath("/var/x")` stays absolute. `PathHelper.Combine` strips
  the leading separator so the two paths combine on both platforms.
* `CheckInvalidAttempts` still redirects when `MaxInvalidPasswordAttempts` is 0 or unset (0 >= 0), as before.
* `ResolveUrl`/`ResolveAbsoluteUrl` resolve `~/…` against `Request.PathBase`. Other URLs are returned
  unchanged. With no request context (for example interactive Blazor rendering), the path base configured
  through `CommonConfiguration.Configure(..., pathBase)` is used; when none is configured, the URL is returned
  as-is. Hosts running under a virtual directory should pass `pathBase`.
* Packages:
  * Newtonsoft.Json 13.0.4, Npgsql 11.0.0, Serilog 4.4.1 and Microsoft.CodeAnalysis.CSharp 4.14.0.
  * `Serilog.FullNetFx` and `Mono.Security` are dropped; nothing referenced them (Mono.Security was an
    Npgsql 2.x dependency).
* CLS: the assembly stays `[CLSCompliant(true)]`. Public members whose signatures expose ASP.NET Core or Skia
  types (not CLS-annotated) are marked `[CLSCompliant(false)]` explicitly:
  * the classes `HtmlControlHelper`, `ImageHelper`, `ImageEncoder`, `CommonEndpoints`, `DropDownListHelper` and
    `GridViewSelectTemplate`;
  * `ClientPageRegistry.RenderHead/RenderScripts/FlushAsync`;
  * the HttpContext/ISession/NavigationManager overloads in `PageUtility`;
  * `Conversion.ConvertImageToByteArray`/`TryCastByteArray`;
  * `ParameterHelper.AddBigintArrayParameter` (Npgsql types).

  The project builds with no CLS warnings.
