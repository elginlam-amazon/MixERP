# MixERP.Net.Core.Modules.Purchase — migration notes

.NET Framework 4.5.1 WebForms module (18 `.ascx` user controls + 5 `.asmx` JSON script services) →
Blazor Server Razor class library (`Microsoft.NET.Sdk.Razor`, `net10.0-windows`, `EnableWindowsTargeting=true`).
The module references `MixERP.Net.FrontEnd.Shared` (not the host) and follows the MODULE CONTRACT in
`FrontEnd/MixERP.Net.FrontEnd/MIGRATION-NOTES.md`.

## Route table

All pages inherit `MixERPUserControl` (or `TransactionCheckListControl`) and carry `@attribute [Authorize]`
(replaces the `Modules/web.config` deny-anonymous rule).

| Route | Component | Base | Render mode | Layout |
|---|---|---|---|---|
| `/Modules/Purchase/Index.mix` | `Purchase.Index` | MixERPUserControl | static SSR | BackendMaster |
| `/Modules/Purchase/DirectPurchase.mix` | `Purchase.DirectPurchase` (StockTransactionView) | MixERPUserControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/GRN.mix` | `Purchase.GRN` (StockTransactionView) | MixERPUserControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Order.mix` | `Purchase.Order` (StockTransactionView, merge to GRN) | MixERPUserControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Return.mix` | `Purchase.Return` (StockTransactionView) | MixERPUserControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Reorder.mix` | `Purchase.Reorder` (grid + reorder.js) | MixERPUserControl, ITransaction | static SSR | BackendMaster |
| `/Modules/Purchase/Entry/DirectPurchase.mix` | `Purchase.Entry.DirectPurchase` (StockTransactionForm) | MixERPUserControl, ITransaction | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Entry/GRN.mix` | `Purchase.Entry.GRN` (StockTransactionForm) | MixERPUserControl, ITransaction | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Entry/Order.mix` | `Purchase.Entry.Order` (StockTransactionForm) | MixERPUserControl, ITransaction | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Entry/Return.mix` | `Purchase.Entry.Return` (StockTransactionForm) | MixERPUserControl, ITransaction | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Confirmation/DirectPurchase.mix` | Checklist | TransactionCheckListControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Confirmation/GRN.mix` | Checklist | TransactionCheckListControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Confirmation/Order.mix` | Checklist (non-GL) | TransactionCheckListControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Confirmation/Return.mix` | Checklist | TransactionCheckListControl | InteractiveServer | BackendMaster |
| `/Modules/Purchase/Reports/DirectPurchaseInvoiceReport.mix` | WebReport `Purchase.Invoice.xml` | MixERPUserControl | static SSR | MixERPReportMaster |
| `/Modules/Purchase/Reports/GRNReport.mix` | WebReport `Purchase.GRN.xml` | MixERPUserControl | static SSR | MixERPReportMaster |
| `/Modules/Purchase/Reports/PurchaseOrderReport.mix` | WebReport `Purchase.Order.xml` | MixERPUserControl | static SSR | MixERPReportMaster |
| `/Modules/Purchase/Reports/PurchaseReturnReport.mix` | WebReport `Purchase.Return.xml` | MixERPUserControl | static SSR | MixERPReportMaster |

## Endpoints (`AsmxEndpoint.MapAsmx`, `{"d":…}` / `500 {"Message"}` envelope, `.RequireAuthorization()`)

| URL | Handler | Returns |
|---|---|---|
| `POST /Modules/Purchase/Services/Entry/DirectPurchase.asmx/Save` | `Services.Entry.DirectPurchase.Save` | `long` |
| `POST /Modules/Purchase/Services/Entry/GRN.asmx/Save` | `Services.Entry.GRN.Save` | `long` |
| `POST /Modules/Purchase/Services/Entry/Order.asmx/Save` | `Services.Entry.Order.Save` | `long` |
| `POST /Modules/Purchase/Services/Entry/Return.asmx/Save` | `Services.Entry.Return.Save` | `long` |
| `POST /Modules/Purchase/Services/Entry/Reorder.asmx/Save` | `Services.Entry.Reorder.Save` (`Collection<Data.Models.Reorder> details`) | `bool` |

## Host wiring (final wiring step — the host is NOT edited by this module step)

1. `MixERP.Net.FrontEnd.csproj` MODULE WIRING POINT:
   `<ProjectReference Include="Modules\Purchase\MixERP.Net.Core.Modules.Purchase.csproj" />`.
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies`:
   `typeof(MixERP.Net.Core.Modules.Purchase.Index).Assembly` (drives Router `AdditionalAssemblies` and
   `MapRazorComponents().AddAdditionalAssemblies(...)`). No `ModuleRegistry.Map` entries are needed (every page has `@page`).
3. Program.cs MODULE WIRING POINT (endpoints): `app.MapPurchaseEndpoints();` (or the contract-named alias
   `app.MapPurchaseServices();` — call ONE of them, once)
   (`MixERP.Net.Core.Modules.Purchase.PurchaseEndpointRouteBuilderExtensions`).
4. Program.cs MODULE WIRING POINT (services): nothing. The module registers no services, so there is no
   `AddPurchaseServices` (it would be empty).

## Static web assets (RCL `wwwroot`, absolute URLs because of `<base href="/">`)

* `/_content/MixERP.Net.Core.Modules.Purchase/scripts/entry/directpurchase.js`, `grn.js`, `order.js`, `return.js`
  (were `Modules/Purchase/Scripts/Entry/*.js`). The only change: the `#SaveButton` click binding is delegated and
  namespaced (`$(document).off("click.purchaseEntry", "#SaveButton").on(...)`) and re-queries the button, so the
  prerender + interactive passes never double-bind. Payloads, URLs and redirects are unchanged.
  The entry pages register their script through `ClientPageRegistry` (`PageUtility.RegisterJavascript`); it is emitted
  by the layout outlet when prerendered and flushed (`Registry.FlushAsync(JS)`) in the circuit, once per key.
* `/_content/MixERP.Net.Core.Modules.Purchase/scripts/reorder.js` and `css/reorder.css`: the inline `<script>` and
  `<style>` of `Reorder.ascx` (Razor components cannot contain `<script>`). The CSS is linked through the layout
  `StyleSheetContentPlaceholder` section; the script is registered in `ClientPageRegistry`, so it runs after
  `#ReorderGrid` is in the DOM.

## Report definitions (publish note)

`Reports/Source/Purchase.{GRN,Invoice,Order,Return}.xml` stay at `Modules/Purchase/Reports/Source/` (resolved by
`PageUtility.MapPath("~/Modules/Purchase/Reports/Source/...")` against the HOST content root). They contain SQL and must
NOT be moved to `wwwroot`. A published host must carry `Modules/Purchase/Reports/Source/*.xml`.

## Deleted configuration files

* `Web.config`, `Web.Debug.config`, `Web.Release.config`: only `compilation`/`httpRuntime` and System.Web.Razor binding
  redirects — no appSettings, no connection strings, nothing to move to appsettings.
* `Services/web.config`: `customErrors mode="Off"`; equivalent to the `AsmxEndpoint` 500 envelope, which returns `ex.Message`.
* `packages.config` (Serilog 1.5.7 → `PackageReference` Serilog 4.4.1) and `Properties/AssemblyInfo.cs` (attributes moved
  into the csproj).

## Kept original behaviour / quirks

* `Entry/Return.mix` without a valid `TranId` redirects (full load) to `/Modules/Sales/Return.mix` and renders nothing,
  exactly as the original `Response.Redirect` did (the Sales target is an original quirk).
* Each report page passes its parameter list twice (`AddParameterToCollection(list)` was called twice); the Purchase
  Return report list also contains the same `@transaction_master_id` entry twice. `PurchaseOrderReport` uses
  `@non_gl_stock_master_id`. The parameter value is the raw `TranId` query value (null when missing).
* `reorder.js` keeps `e.stopPropagation()` with an undefined `e`, and reads column 16 of a 15-column grid. The grid keeps
  the GridView layout (header is the first `<tr>`, no `<thead>`, 15 columns in the original order), because the script
  selects cells by position. An empty data source renders no table (GridView without EmptyDataTemplate).
* `Reorder.ascx.cs` `ReorderButton_Click` was empty and never wired (the button calls the client-side
  `ReorderInputButtonClick()`); it was dropped.
* `Index.mix` had no markup and an empty `OnControlLoad`; it renders the empty `<div class="container">` that the
  Modules host page wrapped controls in.
* `Request["TranId"]` (query, form, cookies, server variables) is now read from the query string only, which is where every
  caller puts it (`?TranId=`).
* Prerendering: interactive pages run `OnControlLoad` once in the prerender pass and once in the circuit (e.g. the
  `Parties.GetEmailAddress` lookup on the confirmation pages).

## Parity checks

* AuthZ: 18/18 pages `@attribute [Authorize]`; 5/5 endpoints `.RequireAuthorization()`. `ITransaction` kept on
  Entry/DirectPurchase, Entry/GRN, Entry/Order, Entry/Return and Reorder (restricted-mode redirect by the base);
  confirmations pass `RestrictedTransactionMode = IsRestrictedMode`. No page overrode `AccessLevel` (PolicyBased).
* Background jobs / startup tasks / cache writes: none in this module (no timers, hosted services or cache usage).
* Localization: every `Titles.*`/`Warnings.*` key of the original is still read through `MixERP.Net.i18n.Resources`;
  `Resources.Titles.NothingSelected()` is still used client-side in `reorder.js`.

## Dependencies / runtime

* Library URLs used by the pages resolve once the owning modules are wired: Inventory `PartyData.asmx`/`ItemData.asmx`,
  BackOffice `TaxData.asmx`, Finance `AccountData.asmx` and `/Modules/Finance/Reports/GLAdviceReport.mix`.
* `net10.0-windows` (TransactionChecklist → HtmlParser): the host needs the Windows Desktop runtime.
* `Entry/GRN.mix` consumes the `"Product"` merge session written by the Order view's merge hand-off; it is reached by a
  full page load.
