# MixERP.Net.Core.Modules.BackOffice — migration notes (WebForms module, .NET Framework 4.5.1 → Blazor Server RCL, net10.0-windows)

* Baseline commit: `4187d0d6c9cef5fba908bece247fdd06671a568a`.
* Project path (verified with `realpath`, no symlink):
  `/data/code/src/FrontEnd/MixERP.Net.FrontEnd/Modules/BackOffice/MixERP.Net.Core.Modules.BackOffice.csproj`.
* Binding contract: host `MixERP.Net.FrontEnd/MIGRATION-NOTES.md` → **MODULE CONTRACT** (a)–(h), and
  `MixERP.Net.FrontEnd.Shared/MODULE-USAGE.md`.

> All sections are complete (checklist tasks 1–120).

## Project file (tasks 2–7, 18)

* SDK-style `Microsoft.NET.Sdk.Razor` (Razor class library), `net10.0-windows` + `EnableWindowsTargeting=true`
  (the Shared RCL is `net10.0-windows`: Checklist → TransactionChecklist → HtmlParser; contract (a)).
  `<FrameworkReference Include="Microsoft.AspNetCore.App" />` supplies Blazor, minimal APIs and ASP.NET Core SignalR.
* `RootNamespace`/`AssemblyName` `MixERP.Net.Core.Modules.BackOffice`, `OutputType` Library, `ImplicitUsings`/`Nullable`
  disabled, `SignAssembly` with `Mix Open Foundation.snk`, `CodeAnalysisRuleSet ..\..\..\..\MixERP.ruleset` (same
  settings as the Shared RCL and the migrated Finance/Purchase modules).
* `GenerateAssemblyInfo=false`: `Properties/AssemblyInfo.cs` is kept unchanged (title, company, copyright,
  `NeutralResourcesLanguage("en")`, `ComVisible(false)`, Guid `6b57e4f6-…`, versions `1.2.0.1` / `1.2.0.1 RC`,
  `CLSCompliant(true)`) and now also declares `[assembly: SupportedOSPlatform("windows")]` (host precedent — the SDK
  would otherwise generate it for a `-windows` TFM).
* Removed: `ProjectTypeGuids`, IIS Express / `WebProjectProperties`, `OutputPath ..\..\bin\` (modules are now referenced
  RCLs, not dlls copied into the host `bin`), the WebApplication and NuGet.targets imports, `EnsureNuGetPackageBuildImports`,
  all explicit `<Compile>`/`<Content>`/`<None>` items (SDK globbing), the empty `Reports\` folder item, and all GAC
  `<Reference>`s (System.Web*, System.Web.Extensions/Services/DynamicData/Entity/ApplicationServices, System.Drawing,
  System.EnterpriseServices, System.Configuration, System.IO.Compression(.FileSystem), Microsoft.VisualBasic,
  Microsoft.CSharp, …). `System.IO.Compression.ZipFile` and `Microsoft.VisualBasic.FileIO.FileSystem` (used by DbHub)
  are in-box on net10.0. No `<Compile Remove>` anywhere.
* ProjectReferences: `MixERP.Net.FrontEnd.csproj` (host) → `..\..\..\MixERP.Net.FrontEnd.Shared\MixERP.Net.FrontEnd.Shared.csproj`
  (contract (a); the host will reference this module, the reverse would be a cycle). The other 11 are kept with on-disk
  casing: ApplicationState (`MixER.Net.StateServer\MixERP.Net.ApplicationState.csproj`), Entities, Framework, i18n,
  PetaPoco, `MixERP.Net.Common` (was `MixERP.net.Common` — wrong case on Linux), WebControls.AttachmentFactory,
  WebControls.Common, WebControls.ScrudFactory, WebControls.StockTransactionFactory,
  `WebControls.StockTransactionView\MixERP.Net.WebControls.StockTransactionViewFactory.csproj`, BackOffice.Data.
* `mixerp.licenseheader` kept as a linked `<None>`. `Package.xml`, `SQL/Menu.sql`, `SQL/Module.sql` (installer
  metadata) and `Mix Open Foundation.snk` are `None` items through the SDK default glob (not compiled, not embedded,
  not served).

## Packages (task 5)

| packages.config | New |
|---|---|
| `Newtonsoft.Json` 6.0.4 | `Newtonsoft.Json` 13.0.4 (solution-wide version) |
| `Serilog` 1.5.7 (incl. `Serilog.FullNetFx`) | `Serilog` 4.4.1 (solution-wide version). The static `Log` API used by the module is unchanged; the sinks are configured by the host (`Application/LogManager.cs`). |
| `Microsoft.AspNet.SignalR`, `.Core`, `.SystemWeb`, `Microsoft.Owin`, `.Host.SystemWeb`, `.Security`, `Owin` | ASP.NET Core SignalR / hosting from the shared framework (no package) |
| `jQuery` 1.6.4, `Microsoft.AspNet.SignalR.JS` 2.2.0 | served by the host: `/scripts/jquery-1.6.4*.js`, `wwwroot/lib/microsoft-signalr` + the `signalr-hubs.js` façade (`dbHub` is already in `ModuleHubs`) |

SkiaSharp (ImageHandler resize) comes transitively from `MixERP.Net.Common` (4.159.0 + Linux native assets).
`packages.config` deleted.

## Static assets (tasks 8–15)

* `<StaticWebAssetBasePath>Modules/BackOffice</StaticWebAssetBasePath>`: the RCL `wwwroot/` is served at
  `/Modules/BackOffice/...` instead of `/_content/MixERP.Net.Core.Modules.BackOffice/...`, so the legacy script URLs stay
  byte-identical. The host serves RCL assets through `UseStaticFiles` / `MapStaticAssets`; static-asset endpoints are
  literal routes and outrank the `/Modules/{*path}` catch-all page. The host `LegacyAssetPathRewriteMiddleware` only
  touches `/scripts`, `/static`, … top-level directories, not `/Modules`.

| Old file | New file | URL (unchanged) |
|---|---|---|
| `Scripts/Admin/DatabaseBackup.ascx.js` | `wwwroot/Scripts/Admin/DatabaseBackup.ascx.js` | `/Modules/BackOffice/Scripts/Admin/DatabaseBackup.ascx.js` |
| `Scripts/Admin/ReportWriter.ascx..js` (double dot kept) | `wwwroot/Scripts/Admin/ReportWriter.ascx..js` | `/Modules/BackOffice/Scripts/Admin/ReportWriter.ascx..js` |
| `Scripts/AttachmentManager.ascx.js` | `wwwroot/Scripts/AttachmentManager.ascx.js` | `/Modules/BackOffice/Scripts/AttachmentManager.ascx.js` |
| `Scripts/Flags.ascx.js` | `wwwroot/Scripts/Flags.ascx.js` (Scrud re-render hook: task 70) | `/Modules/BackOffice/Scripts/Flags.ascx.js` |
| `Scripts/OTS/OpeningInventory.ascx.js` | `wwwroot/Scripts/OTS/OpeningInventory.ascx.js` | `/Modules/BackOffice/Scripts/OTS/OpeningInventory.ascx.js` |
| `Scripts/Policy/MenuAccess.ascx.js` | `wwwroot/Scripts/Policy/MenuAccess.ascx.js` (interop hook: task 88) | `/Modules/BackOffice/Scripts/Policy/MenuAccess.ascx.js` |

* Contents moved unchanged. None of the six module scripts defines a global `pageLoad` (grep: 0 hits), so the bundled
  `scrud.js` keeps owning it (contract (g)).
* Deleted vendored package content: `Scripts/jquery-1.6.4.js`, `jquery-1.6.4.min.js`, `jquery-1.6.4-vsdoc.js`,
  `jquery.signalR-2.2.0.js`, `jquery.signalR-2.2.0.min.js`. Each is byte-identical (SHA-256) to the copy in the host
  `wwwroot/scripts/` (`54964f8b…`, `951d6bae…`, `9e0a641d…`, `e090a008…`, `8f8daa07…`), and nothing in the module
  referenced them (only the old csproj listed them). The empty `Scripts/` tree was removed.

## Configuration (tasks 16–17)

* `Web.config` (`compilation debug`, `httpRuntime targetFramework`, System.Web.Razor/WebPages binding redirects),
  `Web.Debug.config`, `Web.Release.config` (XDT samples only): no appSettings, connection strings or secrets — nothing to
  port; deleted.
* `Services/web.config` (`customErrors mode="Off"`): deleted. The Shared `AsmxEndpoint` already returns
  `500 {"Message": ex.Message, ...}` in every environment, which is what `customErrors Off` gave the jQuery callers.

## Razor imports (task 19)

`_Imports.razor`: System, System.Globalization, System.Collections.Generic, System.Linq, System.Threading.Tasks,
Microsoft.AspNetCore.Authorization, Microsoft.AspNetCore.Components (+ .Authorization, .Web, .Sections, .Routing),
Microsoft.JSInterop, `static Microsoft.AspNetCore.Components.Web.RenderMode`, MixERP.Net.FrontEnd (layouts),
MixERP.Net.FrontEnd.Base, MixERP.Net.FrontEnd.Controls, MixERP.Net.Framework, MixERP.Net.Framework.Controls,
MixERP.Net.Common, .Helpers, .Extensions, MixERP.Net.i18n.Resources, MixERP.Net.ApplicationState.Cache,
MixERP.Net.WebControls.Common, MixERP.Net.WebControls.AttachmentFactory. No type-name collisions between these
namespaces (checked). `[Authorize]` is declared explicitly on every page (auditable); `_Imports` carries no `@attribute`.
`MixERP.Net.Core.Modules.BackOffice._Imports` is a convenient assembly anchor for the host.

## Models (tasks 20–23)

`Models/Report.cs`, `ReportDefinition.cs`, `ReportParser.cs`: `HostingEnvironment.MapPath(ConfigurationHelper.GetReportParameter("ReportContainer"))`
→ `PageUtility.MapPath(...)` (MixERP.Net.Common; `~/` paths resolve against the host content root through
`CommonConfiguration.MapPath`, rooted paths are normalized). `Models/ReportBuilder.cs`: `HostingEnvironment.MapPath("~/License.txt")`
→ `PageUtility.MapPath("~/License.txt")` (the host publishes `License.txt` to the content root). `using System.Web.Hosting`
removed; all other logic unchanged.

## Host wiring (to be added by the solution-wiring step — do NOT edit the host from the module step)

1. `MixERP.Net.FrontEnd.csproj` MODULE WIRING POINT:
   `<ProjectReference Include="Modules\BackOffice\MixERP.Net.Core.Modules.BackOffice.csproj" />` (keep the
   `Modules/**` `DefaultItemExcludes`, so the module files are not compiled twice).
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies`: add
   `typeof(MixERP.Net.Core.Modules.BackOffice.Index).Assembly` (or `typeof(MixERP.Net.Core.Modules.BackOffice._Imports).Assembly`).
   This single list drives the Router `AdditionalAssemblies` (interactive routing), `MapRazorComponents<App>().AddAdditionalAssemblies(...)`
   (static SSR routing) and `WidgetRegistry.RegisterAssemblies(...)` (the two dashboard widgets). No `ModuleRegistry.Map`
   entries are needed: every page has its own `@page "/Modules/BackOffice/<path>.mix"` route.
3. `Program.cs` MODULE WIRING POINT (endpoints), after `UseSession`/`UseAuthorization`, next to the existing
   `MapFrontEndServices()`:
   ```csharp
   app.MapHub<MixERP.Net.Core.Modules.BackOffice.Hubs.DbHub>("/signalr/dbHub");
   app.MapBackOfficeEndpoints();   // 11 ASMX endpoints (/Modules/BackOffice/Services/...) + ImageHandler.ashx, all RequireAuthorization()
   ```
4. `Program.cs` MODULE WIRING POINT (services): **nothing** — `AddBackOfficeServices` is not required; the module
   registers no services (it uses the host's `ClientPageRegistry`, `IHttpContextAccessor`, session and SignalR).
5. Static assets: nothing to add — the host's `UseStaticFiles` / `MapStaticAssets` serve `/Modules/BackOffice/Scripts/...`
   from the referenced RCL.

## Menu data note (task 94)

`core.menus` points to `~/Modules/BackOffice/Policy/Store.mix`; in WebForms that resolved to the non-existent
`Policy/Store.ascx` (the module host rendered an empty container). Parity is kept: no `Store.mix` route is added, the
catch-all `/Modules/{*path}` renders the same empty container. The store access policy page is reachable at
`/Modules/BackOffice/Policy/StoreAccess.mix`. The menu row is a pre-existing data issue.

The same applies to the `core.menus` rows `~/Modules/BackOffice/Admin/CheckUpdates.mix` and
`~/Modules/BackOffice/Admin/LocalizeMixERP.mix` (and `~/Modules/Sales/Index.mix`): the original module had no matching
`.ascx`, so they render the same empty `/Modules/{*path}` container as before (the update check itself lives at the host
page `/Modules/Update.aspx`). Pre-existing data issues, kept for parity.

## File map (filled in by the conversion steps)

| Legacy | New | Step |
|---|---|---|
| 47 routable `*.ascx` (root 16 incl. Index and AttachmentManager, Admin 6, OTS 9, Policy 6, Tax 10) | same folder/stem `.razor`, same namespace + class, `@page "/Modules/BackOffice/<folder>/<Name>.mix"` | Specialists 3–8 |
| `Widgets/LinksWidget.ascx`, `Widgets/OfficeInformationWidget.ascx` | `Widgets/*.razor` (`MixERPWidget`, `[WidgetSource("/Modules/BackOffice/Widgets/<Name>.ascx")]`) | Specialist 4 |
| `Services/TaxData.asmx` (GetSalesTax, GetSalesTaxes, GetSalesTaxId), `Services/Attachments.asmx` (DeleteAttachment, GetAttachments, Save), `Services/OTS/OpeningInventory.asmx` (Save), `Services/Admin/ReportWriter.asmx` (GetTable, SaveReport, GetReports, GetDefinition) | `MapAsmx` endpoints at the same URLs (`MapBackOfficeEndpoints`) | Specialist 2 |
| `Handlers/ImageHandler.ashx` | minimal-API GET endpoint at `/Modules/BackOffice/Handlers/ImageHandler.ashx` (SkiaSharp) | Specialist 2 |
| `Hubs/DbHub.cs` (SignalR 2) | ASP.NET Core `Hub` `MixERP.Net.Core.Modules.BackOffice.Hubs.DbHub` | Specialist 2 |

## Services, handler and hub (tasks 25–38, Specialist 2)

* `Services/BackOfficeEndpoints.cs` (`[CLSCompliant(false)] public static class BackOfficeEndpoints`):
  `MapBackOfficeEndpoints()` = `MapBackOfficeServices()` + `MapBackOfficeImageHandler()`. `MapBackOfficeServices()` maps the
  11 ASMX methods through the Shared `AsmxEndpoint.MapAsmx` at the unchanged URLs, each `.RequireAuthorization()`:
  `TaxData.asmx/{GetSalesTax,GetSalesTaxes,GetSalesTaxId}`, `Attachments.asmx/{DeleteAttachment,GetAttachments,Save}`,
  `OTS/OpeningInventory.asmx/Save`, `Admin/ReportWriter.asmx/{GetTable,SaveReport,GetReports,GetDefinition}`.
  The hub is not mapped here (host: `app.MapHub<DbHub>("/signalr/dbHub")`).
* The four `WebService` classes became static classes with the same names/namespaces and method bodies
  (`Services/TaxData.cs`, `Services/Attachments.cs`, `Services/OTS/OpeningInventory.cs`, `Services/Admin/ReportWriter.cs`).
  `System.Web.UI.WebControls.ListItem` → `Services/Models/ListItem.cs` (`Text`, `Value`, `Selected`=false, `Enabled`=true;
  the never-read `Attributes` member is not emitted). Serilog warnings + rethrow, the `ArgumentNullException(title)`
  quirk of `SaveReport` and the `GetTable` double encoding are kept.
* `OpeningInventory.Save(DateTime valueDate, …)`: the client posts `JSON.stringify(Date)` (ISO-8601 UTC). AsmxEndpoint binds
  DateTime through `MicrosoftDateTimeConverter` = `DateTime.Parse(text, InvariantCulture)` (local time), the same
  conversion the ASMX binder applied — no adapter needed. `JavaScriptSerializer.Deserialize<dynamic>` → Newtonsoft `JToken`
  (strings verbatim, decimals), row indexes 0/2/3/4/5 unchanged.
* `Services/VirtualPathMapper.cs` (internal): `Server.MapPath`/`HostingEnvironment.MapPath` semantics — `"~/x"`, `"/x"` map
  below the host content root (via `PageUtility.MapPath("~/…")`), relative paths against the former handler directory.
  Needed because `PageUtility.MapPath` treats `"/Backups/"` / `"/Resource/…"` as physical paths (file-system root on Linux).
* `Handlers/ImageHandlerEndpoint.cs`: `GET /Modules/BackOffice/Handlers/ImageHandler.ashx?Path=&W=&H=` (authorized).
  SkiaSharp `SKBitmap.Decode` + `ImageHelper.GetResizedImage`; undecodable file → host `wwwroot/static/images/document.png`;
  Content-Type from the requested file extension; `Cache-Control: public, max-age=2592000`, `Expires` +1 month,
  `Last-Modified: DateTime.Now.ToShortDateString()`; missing file → empty 200; mapped path outside the content root → 404.
* `Hubs/DbHub.cs`: ASP.NET Core `Hub`, `[Authorize]`, `[CLSCompliant(false)]`, injects `IHubContext<DbHub>`.
  `public async Task BackupDatabase(string fileName)`; catalog = `AppUsers.GetCurrent(globalLoginId).Catalog`
  (`Context.User.Identity.Name`). pg_dump batch file unchanged (`pg_dump.exe`, Windows only as before); process output/error
  lines are queued on a `Channel<string>` and sent as `getNotification(line)` to the calling connection by one awaited pump
  drained before the method continues; then (former `Process.Disposed` handler) batch removal, resource copy
  (`Microsoft.VisualBasic.FileIO.FileSystem.CopyDirectory`), zip + delete, `backupCompleted("")`, then
  `backupCompleted(<success message + /Backups/<name>.zip link>)` — same order as before. Client names camelCase:
  `getNotification`, `backupCompleted`, `backupFailed`. The `/Backups` download URL is served by the host (`Program.cs`
  `/Backups` static branch, authenticated).
* Deleted: `Services/TaxData.asmx(.cs)`, `Services/Attachments.asmx(.cs)`, `Services/OTS/OpeningInventory.asmx(.cs)`,
  `Services/Admin/ReportWriter.asmx(.cs)`, `Handlers/ImageHandler.ashx(.cs)`.

## Pages and widgets (tasks 39–89)

Every `.ascx` became a `.razor` in the same folder with the same stem, namespace and class name, `@attribute [Authorize]`,
`@attribute [CLSCompliant(false)]` (the Shared base classes are not CLS-compliant), `@inherits MixERPUserControl`
(widgets: `MixERPWidget`), the original `AccessLevel` override, `OnControlLoad` with the ported body, and
`GetDisplayFields()`/`GetDisplayViews()` copied verbatim (including the `office.departments.deparment_id` typo in Users).
Originals (`.ascx`, `.ascx.cs`, `.ascx.designer.cs`) deleted after each replacement compiled.

| Area | Pages | Render mode |
|---|---|---|
| Root | CashRepositories, Counters, Counties, Countries, Departments, Entities, FiscalYear, Flags, Frequency, Industries, Offices, Roles, States, Users | InteractiveServer (`<Scrud>`) |
| Root | Index (empty original), AttachmentManager | static SSR |
| Tax | CountySalesTaxes, SalesTaxDetails, SalesTaxExemptDetails, SalesTaxExempts, SalesTaxTypes, SalesTaxes, StateSalesTaxes, TaxAuthorities, TaxExemptTypes, TaxMaster | InteractiveServer |
| OTS | AttachmentParameters, CurrencylayerParameters, DatabaseParameters, MessagingParameters, MixERPParameters, OpenExchangeRatesParameters, ScrudFactoryParameters, Switches | InteractiveServer |
| OTS | OpeningInventory (`ITransaction`) | static SSR |
| Policy | ApiAccess, AutoVerification, MenuAccess, VoucherVerification | InteractiveServer |
| Policy | GLAccess, StoreAccess (empty originals) | static SSR |
| Admin | ChangePassword (+ `ChangePasswordControl.razor`), DatabaseStatistics | InteractiveServer |
| Admin | DatabaseBackup (JS + SignalR), ReportWriter (static markup + JS), NewCompany, Restore (empty originals) | static SSR |
| Widgets | LinksWidget, OfficeInformationWidget (`[WidgetSource("/Modules/BackOffice/Widgets/<Name>.ascx")]`) | static |

Deliberate decisions / deviations:
* **AttachmentManager is static SSR** (the plan said InteractiveServer): the page has no server events, and
  `AttachmentManager.ascx.js` binds `#images`/`#SaveButton` at load; an interactive re-render would replace the prerendered
  DOM and leave Save unbound. Static rendering matches the original behaviour.
* **Flags colorpicker scripts** go to `BottomScriptContentPlaceholder` (not `ScriptContentPlaceholder`): they are jQuery UI
  plugins and the head section renders before the jQuery bundle; in the original they sat in the body after it.
  `Flags.ascx.js` re-runs `AsyncListener()` after Scrud re-renders through a debounced `MutationObserver` on
  `#FlagsScrudContainer` (replaces the ASP.NET AJAX `Page_EndRequest` trigger); inputs already initialized are skipped.
* **ApiAccess**: `Sys.WebForms.PageRequestManager.add_endRequest(addPocoSelect)` → debounced `MutationObserver` on
  `#ApiAccessScrudContainer`; `GetPocos()` tolerates `ReflectionTypeLoadException` (uses the types that loaded).
* **MenuAccess**: `MenuAccess.ascx.js` exposes `window.menuAccessInitialize` (called on ready and by the page after every
  grid bind, idempotent handlers) and `updateSelection()` returns the joined ids for the Save handler (JS interop).
  **Intended change (task 116):** after Save the `ReturnUrl` is followed only when it is a local URL (same rule as
  ScrudForm); other values are logged and ignored (open-redirect hardening).
* **DatabaseStatistics**: `OnClientClick="return confirm(..)"` → `await JS.InvokeAsync<bool>("confirm", question)` before
  Vacuum / VacuumFull / Analyze.
* **Errors in interactive handlers** (DatabaseStatistics maintenance buttons, MenuAccess Show/Save, ChangePassword Update):
  the layout `<ErrorBoundary>` is rendered statically and does not see exceptions raised by interactive event handlers, so
  these handlers catch the exception and render the Shared `LayoutErrorHandler` with it (MixERPException → runtime error
  page via session/one-time token; anything else is rethrown, as Application_Error received it before).
* **ChangePassword**: `ChangePasswordControl` takes `EventReceiver="this"` from the page and dispatches the Update click
  through the page's `IHandleEvent` (MixERPUserControl), so the per-postback checks (SetCulture, CheckForceLogOffFlags,
  redirect guard) run before `SetNewPassword`, as the WebForms postback of the hosting page did.
* Not changed (pre-existing behaviour, flagged for the solution owner): `Admin/ReportWriter.asmx/GetTable` executes the
  posted SQL and `OTS/OpeningInventory.asmx/Save` has no admin check — both only require an authenticated user, exactly as
  the ASMX services did. Consider an admin authorization policy on these two endpoints.
* **DatabaseBackup**: the backup directory is mapped with `VirtualPathMapper` exactly as `DbHub` does, so the listed `*.zip`
  files are those the hub writes; the grid shows only when the directory exists (original behaviour).
* The ASP.NET AJAX `Page_EndRequest` also called `setCurrencyFormat()`/`setNumberFormat()` after partial postbacks; this is
  a host/ScrudFactory concern (not module code) and is noted for the solution step.
