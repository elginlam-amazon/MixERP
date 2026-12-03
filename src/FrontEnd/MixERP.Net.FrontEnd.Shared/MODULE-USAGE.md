# MixERP.Net.FrontEnd.Shared — module usage map

The 8 module projects under `FrontEnd/MixERP.Net.FrontEnd/Modules/<Module>/` used to reference the WebForms host
`MixERP.Net.FrontEnd.csproj` for its `Base` and `Controls` types. Those types now live in this Razor class library
with their **original namespaces**. Each module step replaces
`<ProjectReference Include="..\..\MixERP.Net.FrontEnd.csproj">` with
`<ProjectReference Include="..\..\..\MixERP.Net.FrontEnd.Shared\MixERP.Net.FrontEnd.Shared.csproj" />`.

**Target framework:** this library is `net10.0-windows` (+ `EnableWindowsTargeting=true`) because
`Controls/CheckList.cs` derives from `TransactionChecklistForm` (`MixERP.Net.WebControls.TransactionChecklist` is
`net10.0-windows` because of `MixERP.Net.HtmlParser`). **All 8 module projects reference it** (the grep found the
FrontEnd ProjectReference in BackOffice, CRM, Finance, Inventory, Manufacturing, POS, Purchase and Sales), so all of
them must target `net10.0-windows` + `EnableWindowsTargeting=true`.

## Grep (baseline module sources, `Modules/*/**/*.cs` + `*.ascx`)

`grep -rhoE "MixERP\.Net\.FrontEnd(\.[A-Za-z]+)+"` over the module projects:

| Namespace | Hits | Provided by |
|---|---|---|
| `MixERP.Net.FrontEnd.Base` | 182 | this library, `Base/` (namespace unchanged) |
| `MixERP.Net.FrontEnd.Controls` | 114 | this library, `Controls/` (namespace unchanged) |
| `MixERP.Net.FrontEnd.csproj` (ProjectReference) | 8 | replace with `MixERP.Net.FrontEnd.Shared.csproj` |
| `MixERP.Net.FrontEnd.Modules` | 6 | host only (`Modules/Default|FirstSteps|Update.aspx`, not module projects) |

No `.ascx` file references a `MixERP.Net.FrontEnd.*` symbol directly (the `Inherits=` attributes name module classes).

Per module (files using Base/Controls; base classes; controls created; members used):

| Module | Files | `MixERPUserControl` | `TransactionCheckListControl` | `new Scrud` | `new WebReport` | `new Checklist` | `override AccessLevel` | `OnControlLoad` | `IsRestrictedMode` | `OverridePath` | `MasterPageId` |
|---|---|---|---|---|---|---|---|---|---|---|---|
| BackOffice | 47 | 47 | 0 | 36 | 0 | 0 | 28 | 49 | 1 | 4 | 0 |
| CRM | 9 | 9 | 0 | 3 | 0 | 0 | 0 | 9 | 0 | 0 | 0 |
| Finance | 29 | 28 | 1 | 9 | 6 | 1 | 0 | 30 | 1 | 5 | 8 |
| Inventory | 34 | 30 | 4 | 16 | 6 | 4 | 0 | 34 | 4 | 8 | 8 |
| Manufacturing | 2 | 2 | 0 | 0 | 0 | 0 | 0 | 2 | 0 | 0 | 0 |
| POS | 2 | 2 | 0 | 0 | 0 | 0 | 0 | 2 | 0 | 0 | 0 |
| Purchase | 18 | 14 | 4 | 0 | 4 | 4 | 0 | 18 | 4 | 12 | 4 |
| Sales | 38 | 32 | 6 | 9 | 10 | 6 | 1 | 43 | 6 | 18 | 10 |

(`OnControlLoad` counts include the 8 widgets, which derive from the Framework's `MixERPWidget`, not from this library.)

## Symbol → Shared type

| Legacy symbol (used by modules) | Shared type / member | Notes |
|---|---|---|
| `MixERP.Net.FrontEnd.Base.MixERPUserControl` | `Base/MixERPUserControl.cs` — `public abstract class MixERPUserControl : MixERPUserControlBase` (Blazor `ComponentBase`) | 166 uses |
| `MixERPUserControl.OnControlLoad(object, EventArgs)` (override) | inherited abstract `MixERPUserControlBase.OnControlLoad` | invoked automatically by `Initialize()` before the component's `OnInitialized` |
| `MixERPUserControl.AccessLevel` (override) | `public override AccessLevel AccessLevel => PolicyBased` (virtual) | `AdminOnly` / `LocalhostAdmin` enforced by `CheckAccessLevel` |
| `MixERPUserControl.IsRestrictedMode` | same (`!AllowTransactionPosting`) | |
| `MixERPUserControl.IsLandingPage` | same (virtual) | |
| `MixERPUserControl.Initialize()` | same (OnControlLoad → CheckAccessLevel → CheckTransactionPostingStatus); idempotent | runs automatically; explicit calls are no-ops afterwards |
| `MixERPUserControl.OverridePath` / `MasterPageId` / `RemoveTheme` / `ValidDateRequest` (`.ascx` directive attributes) | inherited `[Parameter]`s of `MixERPUserControlBase` | routable components: set them in the component's constructor (the `.ascx` attribute values) and map `MasterPageId` → `@layout MixERPReportMaster` / `MixERPBlankMaster`. Components hosted by `/Modules/{*path}` through `ModuleRegistry.Map`: declare them as metadata — `[MasterPage("~/MixERPReportMaster.Master")]` (`Base/MasterPageAttribute.cs`) or `ModuleRegistry.Map(path, type, masterPageId)`, and `[ModuleControl(OverridePath = ..., IsLandingPage = ..., RemoveTheme = ..., ValidateRequest = ...)]` (`Base/ModuleControlAttribute.cs`); the host never instantiates the component to read them. `RemoveTheme` is a no-op (themes were off) |
| `this.Page`, `this.Request`, `this.Context` inside module controls | `protected HttpContext RequestContext` (cascading SSR HttpContext ?? `HttpContextProvider.Current`), `protected NavigationManager Navigation`, `[CascadingParameter] HttpContext HttpContext` | WebForms page objects do not exist; module steps port the usages |
| `MixERP.Net.FrontEnd.Base.TransactionCheckListControl` | `Base/TransactionCheckListControl.cs` — `public abstract class TransactionCheckListControl : MixERPUserControl`, ctor sets `ValidDateRequest = ValidateRequestMode.Disabled` (Framework enum) | 15 uses |
| `MixERP.Net.FrontEnd.Controls.Scrud` (`new Scrud { ... }` + `ScrudPlaceholder.Controls.Add`) | `Controls/Scrud.cs` — `public sealed class Scrud : ScrudForm`; UserId/UserName/OfficeCode(=OfficeName)/OfficeId/Catalog from `AppUsers` | `<Scrud KeyColumn=".." TableSchema=".." ... />` (ScrudFactory MIGRATION-NOTES) |
| `MixERP.Net.FrontEnd.Controls.WebReport` | `Controls/WebReport.cs` — `public sealed class WebReport : Report`; Catalog from `AppUsers` | `<WebReport Path=".." AutoInitialize="true" Parameters="@lists" />` or `@ref` + `AddParameterToCollection` + `InitializeReport()` (ReportEngine MIGRATION-NOTES) |
| `MixERP.Net.FrontEnd.Controls.Checklist` | `Controls/CheckList.cs` — `public sealed class Checklist : TransactionChecklistForm`; Catalog from `AppUsers` | `<Checklist Text=".." ReportPath=".." OverridePath=".." ... />` |
| widget `.ascx` path in `core.widgets.widget_source` (`Page.LoadControl`) | `Base/WidgetSourceAttribute.cs` + `Base/WidgetRegistry.cs` | each widget component gets `[WidgetSource("/Modules/<Module>/Widgets/<Name>.ascx")]` |
| module `.asmx` services (`[ScriptService]` JSON) | `Base/Services/AsmxEndpoint.cs` — `app.MapAsmx(pattern, handler)` | keep the URLs `/Modules/<Module>/Services/X.asmx/Method` |
| — (layouts) | `Base/MixERPMasterPage.cs` (layout base), `Layouts/*.razor` (added by the layout step) | `@layout MixERPReportMaster` etc. |

Not used by modules (host pages only): `MixERPWebpage`, `MixERPWebReportPage`, `MixERPMasterPage`.

**Uncovered symbols: 0.** Every `MixERP.Net.FrontEnd.Base` / `MixERP.Net.FrontEnd.Controls` type the modules use
(`MixERPUserControl`, `TransactionCheckListControl`, `Scrud`, `WebReport`, `Checklist`) is provided here with the same
name and namespace; the members the modules use (`OnControlLoad`, `AccessLevel`, `IsRestrictedMode`, `OverridePath`,
`MasterPageId`, `IsLandingPage`, `Initialize`) exist with the same names.

## Behaviour of the bases (for module authors)

* `MixERPUserControl.SetParametersAsync` (once per component instance, before `OnInitialized`):
  1. unless `[Parameter] HostedByPage` is true: `MixERPPageGuard.RunPageChecksAsync` — culture, authenticated &
     LoginId==0 → `AppUsers.SetCurrentLogin()` → still 0 → login page; unauthenticated → login page; force-logoff flags;
  2. `Initialize()`: `Log.Verbose("{Control} initialized.")` → `OnControlLoad(this, EventArgs)` → `CheckAccessLevel()`
     (denied → log "Access to {Control} is denied to {User} from {IP}." + navigation to `/Site/AccessIsDenied.aspx`) →
     `CheckTransactionPostingStatus()` (`ITransaction` && !AllowTransactionPosting → `/Site/Exceptions/RestrictedTransactionMode.aspx`).
  3. A redirect sets `IsRedirecting` and the component is neither initialized nor rendered (WebForms
     `Server.Transfer`/`Response.Redirect` ended the request). `Server.Transfer` became a forced navigation (the URL
     changes to the target page).
* Every UI event (the WebForms postback) of a `MixERPUserControl` or `MixERPWebpage` goes through the base's
  `IHandleEvent.HandleEventAsync`: first the postback checks (`RunPageChecksAsync(..., isFirstInitialization: false)` →
  `SetCulture` + force-logoff flags; also for `HostedByPage` controls), the handler is skipped when they redirected, then
  the normal `ComponentBase` dispatch (`InvokeAsync` → `StateHasChanged` → await → `StateHasChanged`). Do not
  re-implement `IHandleEvent` in a module component.
* Layouts (`MixERPMasterPage`) and the host's culture middleware run `MixERPPageGuard.EnsureCurrentLogin` (authenticated
  & LoginId==0 → `SetCurrentLogin`) before rendering, so the layout chrome and JS variables are populated after an
  application restart / cache eviction even though layouts initialize before the page checks.
* `RequestLoginPageAsync` signs out the authentication cookie only (other cookies are kept, as the legacy
  `Request.Cookies.Remove` loop never touched browser cookies).
* Order change vs. the WebForms host: `Modules/Default.aspx` called `plugin.Initialize()` before the page's
  `base.OnInit` login checks. Per design decision 5 the login checks now run first (an unauthenticated user no longer
  executes `OnControlLoad`).
* `MixERPWebpage` (host pages): the same page checks in `SetParametersAsync` before `OnInitialized`; `SkipLoginCheck`,
  `OverridePath`, `IsLandingPage` are plain (virtual) properties — set them in the page constructor.
* `MixERPWebpage.VerifyAccess()` and `GetMenu(int)` (+ the `menus` field) are kept **private and uncalled**, exactly as in
  the original (they were not called there either; `menus` was never assigned).

## Layouts (`Layouts/`, namespace `MixERP.Net.FrontEnd`)

| WebForms master | Layout | Sections (`<SectionContent SectionName="...">`) | Body |
|---|---|---|---|
| `BackendMaster.Master` (Router default) | `BackendMaster` | `ScriptContentPlaceholder`, `StyleSheetContentPlaceholder` (head), `BottomScriptContentPlaceholder` | `@Body` (`BodyContentPlaceholder`) |
| `MixERPMaster.Master` | `MixERPMaster` | same as BackendMaster | `@Body` |
| `MixERPBlankMaster.Master` | `MixERPBlankMaster` | `ContentPlaceHolderHead` (head) | `@Body` |
| `MixERPReportMaster.Master` | `MixERPReportMaster` | `head` (head) | `@Body` (+ `closeWindow()`) |

* Choose a layout with `@layout MixERPReportMaster` / `@layout MixERPBlankMaster` / `@layout MixERPMaster` (default: `BackendMaster`).
* Pages under these layouts must NOT use `<HeadContent>` (the last rendered HeadContent replaces the layout's head);
  use the head sections above. `<PageTitle>` in a page overrides the layout title.
* Each layout also renders `<MixERPPlaceHolder Id="<placeholder id>">` for every placeholder (cascaded
  `PlaceHolderRegistry`), so `AddToMasterPage("<id>", fragment)` keeps working.
* Startup scripts registered through `ClientPageRegistry` (`PageUtility.RegisterJavascript`) are emitted at the end of
  `#form1` by `ClientScriptsOutlet`; meta tags inside the head. Interactive components call `Registry.FlushAsync(JS)`.
* `@Body` is wrapped in `<ErrorBoundary>` → `LayoutErrorHandler` (MixERPException → session + `/Site/RuntimeError`, or —
  without a session, e.g. in an interactive circuit — a one-time `RuntimeErrorTokens` token +
  `/Site/RuntimeError?error=<token>`; other exceptions are rethrown to the host's ApplicationError middleware).
* The host document has `<base href="/">`: every script/style/AJAX/anchor URL must be absolute (`/Modules/<M>/...`,
  `/scripts/...`, `_content/<Assembly>/...`); no relative `../Scripts/`, and no `href="#"` on JavaScript-trigger anchors
  (use `href="javascript:void(0);"`).
* Layouts render statically; sections/cascading values do not reach into interactive re-renders.

## Dashboard widgets (`MixERPWidget.OnControlLoad` invocation rule)

* `Dashboard/Index.aspx` did `LoadControl(item.WidgetSource) as MixERPWidget` → `placeholder.Controls.Add(widget)` →
  `widget.OnControlLoad(widget, new EventArgs())`. The Blazor dashboard (`Components/Pages/Dashboard/Index.razor`,
  static SSR) orders `core.widgets` by `RowNumber`, `ColumnNumber`, groups by row, resolves each
  `WidgetSource` through `WidgetRegistry.Resolve` and renders `<DynamicComponent Type="..." />` (no parameters).
  The dashboard page is **static SSR** (no `@rendermode`), as the WebForms page was a plain render: the widgets' markup
  stays in place, so `sortable.js` (`$('#sortable-container').sortable(...)`) and the widgets' DOM-ready JavaScript bind
  to the final DOM. A widget that needs server event handlers declares its own render mode (`@rendermode
  InteractiveServer` on the widget component) and becomes an interactive island; all other widgets stay static.
* **Rule:** the Framework base `MixERP.Net.Framework.Controls.MixERPWidget` invokes `OnControlLoad(this, new EventArgs())`
  itself, exactly once per component instance, in `SetParametersAsync` — after `[Inject]` services and parameters are
  assigned, before `OnInitialized` and the first render (a host-side `@ref` call could only run after the first
  render, which needed an extra re-render the host cannot trigger). Hosts never call it.
* Widget authors (module steps): derive from `MixERPWidget`, put the old `OnControlLoad` body in the override (build
  the render state there or in `OnInitialized`), add `[WidgetSource("/Modules/<Module>/Widgets/<Name>.ascx")]` matching
  `core.widgets.widget_source`. A widget overriding `SetParametersAsync` must call `base.SetParametersAsync`. Static widgets
  render once per visit, so `OnControlLoad` runs once; a widget declaring `@rendermode InteractiveServer` is prerendered
  and then rendered in the circuit, so its `OnControlLoad` runs once in each pass.
* An unresolved source (module not wired yet) is skipped and logged at Verbose by the dashboard (plus the registry's
  Warning), as `LoadControl → null` rendered nothing.

## `/Modules/{*path}` host (`Components/Pages/Modules/Default.razor`)

* Module components normally carry `@page "/Modules/<Module>/<path>.mix"` and are routed directly (literal routes
  outrank the catch-all). Optionally a module registers `ModuleRegistry.Map("<Module>/<path>", typeof(Component))` at
  startup (host `Components/ModuleRegistry.cs`, MODULE WIRING POINT); the catch-all then renders the
  `MixERPUserControl` through `DynamicComponent` with `HostedByPage = true` (the host page already ran the page checks;
  the component's own `Initialize()` runs once — the host does not call it), inside the layout mapped from the
  component's `[Layout]` attribute or its master page id — `ModuleRegistry.Map(path, type, masterPageId)`, else the
  component's `[MasterPage("...")]` attribute (`MixERPReportMaster.Master` → `MixERPReportMaster`,
  `MixERPBlankMaster.Master` → `MixERPBlankMaster`, `MixERPMaster.Master` → `MixERPMaster`, empty → `BackendMaster`).
  `OverridePath` / `IsLandingPage` / `RemoveTheme` / `ValidDateRequest` come from its `[ModuleControl(...)]` attribute.
  The host reads metadata only; it never instantiates the component (no `Activator.CreateInstance`).
* The plugin part is rendered `InteractiveServer`; only the path string crosses the render-mode boundary.
* An unregistered path renders the empty `<div class="container">` (WebForms: the .ascx did not exist).
