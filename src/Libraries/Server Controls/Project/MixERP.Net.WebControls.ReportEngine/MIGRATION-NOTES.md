# MixERP.Net.WebControls.ReportEngine — migration notes

.NET Framework 4.5.1 WebForms server-control library → `net10.0` Razor class library (Blazor Server).

## Old → new API

| WebForms (before) | Blazor (after) |
|---|---|
| `Report : CompositeControl` | `Report : ComponentBase, IDisposable` (`Report.razor` + `Report/*.cs`). Not sealed; public parameterless ctor (`WebReport : Report` keeps working). |
| `ReportHeader : CompositeControl` | `ReportHeader : ComponentBase, IDisposable` (`ReportHeader.razor` + `ReportHeader/*.cs`). |
| `new WebReport { Path, AutoInitialize = true, ... }; report.AddParameterToCollection(list); Controls.Add(report);` | `<WebReport Path="~/Modules/.../X.xml" AutoInitialize="true" Parameters="@lists" RunningTotalText="@Titles.RunningTotal" NoHeader="true" />` where `lists` is an `IEnumerable<Collection<KeyValuePair<string, object>>>` (one item per datasource, in the order the old code called `AddParameterToCollection`). |
| Imperative: `report.AddParameterToCollection(..); report.InitializeReport();` | Same, through `@ref`: `<WebReport @ref="report" Path="..." AutoInitialize="false" />` then `report.AddParameterToCollection(..); report.InitializeReport();` (e.g. in the Update button handler). A second `InitializeReport()` replaces the output and re-renders. |
| `new ReportHeader()` (no Path → `HeaderPath` config) | `<ReportHeader />` or `<ReportHeader Path="~/..." />`. `GetHtml()` is kept. |
| `ParameterHelper.BindParameters(Server.MapPath(path), list)` / `GetParameters(Server.MapPath(path))` | Unchanged API; pass `PageUtility.MapPath(path)`. |
| `ReportParser.ParseExpression(expr, tables)` | Unchanged. New overload `ParseExpression(expr, tables, globalLoginId)` and `ReportParser.GetCurrentLoginId()`. |
| `ReportInstaller.InstallReport(...)` | Unchanged. |

`[Parameter]`s: `AutoInitialize`, `Catalog`, `ImageButtonCssClass`, `InvalidLocationErrorMessage`, `NoHeader`, `Path`,
`ReportNotFoundErrorMessage`, `RunningTotalText`, `Parameters` (new). `ParameterCollection` (get-only) and
`AddParameterToCollection` are unchanged. A `Catalog` assigned by a derived constructor is kept when the parent
does not pass one.

With `AutoInitialize`, the report is initialized in `OnParametersSet` the first time, and again only when `Path`,
`Catalog` or the `Parameters` instance changes (never on a plain re-render).

## Removed attributes / APIs

- `[ToolboxData]` (designer only).
- 10 × `[assembly: WebResource(...)]` and `[AspNetHostingPermission]` (Code Access Security does not exist on .NET).
- `Page.Server.MapPath` → `PageUtility.MapPath` (content root configured by `CommonConfiguration.Configure`).
- `Page.ResolveUrl` → `PageUtility.ResolveUrl`.
- `Page.Title` → `<PageTitle>` (requires `<HeadOutlet />` in the host).
- The static request context user → `HttpContextProvider.Current?.User` during the HTTP request (SSR/prerender), or the
  cascading `Task<AuthenticationState>` in interactive circuits (`ReportParser.ParseExpression(..., globalLoginId)`).
- `app.config` (Serilog binding redirect only) and `packages.config` deleted; Serilog 1.5.7 → 4.4.1
  (`Serilog.FullNetFx` no longer exists and no sink was configured here).
- `System.Drawing` assembly reference removed: `Color`/`ColorTranslator` come from the in-box, cross-platform
  `System.Drawing.Primitives`. There is no bitmap rendering in this library, so no ImageSharp is needed.

## Embedded scripts (decision)

The migration plan suggested "static web assets". The sibling convention (Flag, AttachmentFactory, WebControls.Common)
was followed instead: the 10 scripts stay embedded resources with explicit `LogicalName`s equal to the former
WebResource names, and are served by `MixERP.Net.Common`'s `MapCommonEmbeddedScripts()` at
`GET /_mixerp/scripts/MixERP.Net.WebControls.ReportEngine/<LogicalName>`. `AddJavascript()` registers them through
`JSUtility.AddJSReference` with the original keys and order: `code128`, `code39`, `ean_upc`, `itf`, `itf14`,
`jsbarcode`, `reportengine_barcode`, `reportengine_jquery_qrcode`, `reportengine_qrcode1`, `reportengine_qrcode2`.
`Scripts/JsBarcode/MIT-LICENSE.txt` is kept.

## Rendered markup (static ids — the host used `clientIDMode="Static"`)

```
<div>
  <input type="hidden" name="ReportHidden" id="ReportHidden"/>
  <input type="hidden" name="ReportTitleHidden" id="ReportTitleHidden" value="{title}"/>
  <div id="ReportParameterPanel" class="report-command hide">
    6 × <input type="image" name id title class src [onclick]/>   (SendEmailImageButton, PrintImageButton, GoTop, GoBottom, FilterImageButton, CloseImageButton)
  </div>
  <div id="report">[ReportHeader]{title}{top}{body}{GridView0..n}{bottom}</div>
</div>
```

The onclick scripts are kept verbatim. The e-mail button had no client script and no server handler (its postback
only re-rendered the page), so it renders without onclick. The image buttons are no longer inside a server form,
so buttons without `return false;` (GoTop, GoBottom, Close) no longer cause a postback; the postback had no
server-side effect.

## Grids and the running-total footer row

Each `<GridViewDataSource Index Style>` becomes a `MixERPGrid` (WebControls.Common binding engine) with
`id="GridView{index}"`, `class="report"`, no grid lines and `style="{xml style};width:100%;border-collapse:collapse;"`.
Header cells are localized with `ResourceManager.GetString(ResourceClassName, header)`; `DecimalFieldIndices` are
re-formatted `{0:N}` with class `text right` (Report/Events.cs, `GridView_RowDataBound`).

GridView always created a hidden footer row that `GridView_DataBound` made visible. `MixERPGrid` has no footer row
type, so the Report keeps its own footer model (Report/Grid.cs, WebControls.Common is unchanged): cells before
`RunningTotalTextColumnIndex` are hidden, the text cell gets `colspan=index+1`, `RunningTotalText`, right-aligned and
bold, and each running-total field index > 0 gets the `{0:N}` sum of the data rows (class `text right`, bold). Footer
cells of Decimal/Double/Single columns carry `text right`. The footer is the last row of `<tbody>` and is rendered
only when the grid has rows and running-total indices are defined.

## Original quirks kept on purpose

- `InitializeLiterals()` defaults ("Report not found.", "Invalid location.", "Total") are applied only on the
  invalid-path branch.
- `CleanUp()` disposes every datasource table except the last one.
- `ReportHeader` wrote `<div>{html}</div>` and then the control's own `<span>`, which received the pending
  `id="reportheader"` attribute: the output is `<div>…</div><span id="reportheader"></span>`. Nothing renders when the
  header path is invalid.
- `GetDictionaryValue` uses the dictionary indexer (throws on a missing key, as before).
- `ParseDataSource` returns null for empty input or a null table collection.
- The pie chart markup keeps the `maring` typo.

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>();`
- Layout: `@Registry.RenderHead()` inside `<HeadContent>`, `@Registry.RenderScripts()` before `</body>`, and
  `<HeadOutlet />` (for `<PageTitle>`). Interactive renders flush pending scripts with `ClientPageRegistry.FlushAsync`
  (done by the component in `OnAfterRenderAsync`).
- `app.MapCommonEmbeddedScripts();`
- `CommonConfiguration.Configure(configuration, contentRoot, pathBase)`, `HttpContextProvider.Configure(accessor)`,
  `CacheFactory.Configure(memoryCache)`, `I18nConfiguration.Configure(...)`.
- App setting `ReportConfigFileLocation` (report parameters: HeaderPath, LogoPath, ImageButtonCssClass, *Icon,
  ResourceClassName, BarCode*, QRCode*).
- Client scripts provided by the host: jQuery, `preparePieChart` (chartjs.js) and `closeWindow` (MixERPReportMaster).
- Optional: `AddCascadingAuthenticationState()` so `{CurrentOffice.*}` tokens resolve in interactive circuits.

## Parity accounting

- Routes/endpoints: no `@page` — the components are embedded by ReportViewer, Header and the module report pages. The
  former `WebResource.axd` URLs are now `/_mixerp/scripts/MixERP.Net.WebControls.ReportEngine/<LogicalName>` (all 10
  logical names verified present in the built assembly).
- Background jobs/startup tasks: none.
- Cache: `ReportParser` reads the per-user `"Dictionary{globalLoginId}"` entry through `CacheFactory` (read-only).
- Authentication/authorization: no rules in this library; the user identity is used only for the CurrentOffice
  dictionary lookup. The components inherit the host page's authorization.
- Localization: `Titles.Email/Print/GoToTop/GoToBottom/Filter/Close` (tooltips), grid headers through
  `ResourceManager`, `{Resources.Class.Key}` tokens, `{0:N}`/`{PrintDate}` formatting in the current culture — all
  evaluated at parameter/initialize time.

## Consumers (adapted in their own migration steps)

- `FrontEnd/MixERP.Net.FrontEnd/Controls/WebReport.cs` (`WebReport : Report`, sets `Catalog` in its ctor).
- `FrontEnd/.../Reports/ReportViewer.aspx.cs` (imperative `AddParameterToCollection` + `InitializeReport`).
- `FrontEnd/.../Reports/Assets/Header.aspx.cs` (`ReportHeader`).
- About 30 module report controls (Sales, Finance, Inventory, Purchase reports).
- `Libraries/Logic/MixERP.Net.ReportManager` (project reference).
