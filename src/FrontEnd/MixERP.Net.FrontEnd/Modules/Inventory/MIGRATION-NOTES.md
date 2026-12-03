# MixERP.Net.Core.Modules.Inventory — migration notes

WebForms module (39 .ascx user controls + 8 .asmx script services) → Razor class library (`Microsoft.NET.Sdk.Razor`,
`net10.0-windows`, Blazor Server components consumed by the host `MixERP.Net.FrontEnd`).

> This file is started by the project/services step (SPECIALIST 1, checklist tasks 1–55). The page specialists and the
> worker append the page route table, the page decisions and the host wiring snippet (task 105).

## Project file and packages (tasks 1–7)

* SDK-style `Microsoft.NET.Sdk.Razor`, `net10.0-windows` + `EnableWindowsTargeting` (the Shared RCL and
  TransactionChecklist are Windows-targeted). `GenerateAssemblyInfo=false`; `Properties/AssemblyInfo.cs` is kept with
  every attribute plus `[assembly: SupportedOSPlatform("windows")]`.
* The `ProjectReference` to the host `MixERP.Net.FrontEnd.csproj` is replaced by
  `..\..\..\MixERP.Net.FrontEnd.Shared\MixERP.Net.FrontEnd.Shared.csproj` (no reverse reference → no cycle).
  `MixERP.net.Common` casing fixed to `MixERP.Net.Common`.
* `packages.config` (Serilog 1.5.7) → `PackageReference` Serilog 4.4.1 (Serilog.FullNetFx merged into Serilog) and
  Newtonsoft.Json 13.0.4 (replaces `JavaScriptSerializer`). Same versions as the Shared/sibling projects (no NU1605).
  Serilog keeps the static `Log` usage, as in the other migrated libraries (the host configures the logger).
* Report XML (`Reports/Source/*.xml`), `SQL/Menu.sql`, `SQL/Module.sql` and `Package.xml` stay in place, outside
  `wwwroot` (they contain SQL and must not be web-served). They are published to `Modules/Inventory/...` under the
  host content root (`CopyToPublishDirectory=PreserveNewest` + `Link`), where `ReportEngine` resolves
  `~/Modules/Inventory/Reports/Source/*.xml` via `PageUtility.MapPath`.
* `_Imports.razor` imports the Blazor, Shared (`MixERP.Net.FrontEnd`, `.Base`, `.Controls`), Framework controls, i18n,
  ApplicationState, Common and WebControls (Common, Flag, ScrudFactory(.Helpers), ReportEngine,
  StockAdjustmentFactory, StockTransactionViewFactory) and Entities(.Contracts) namespaces.

## Deleted configuration files (tasks 8–9)

| File | Content | Why nothing is ported |
|------|---------|-----------------------|
| `Web.config` | `compilation debug/targetFramework`, `httpRuntime targetFramework`, binding redirects for System.Web.Razor / WebPages(.Razor) 3.0 | WebForms/IIS compilation settings and System.Web binding redirects have no ASP.NET Core equivalent; the module has no settings. |
| `Web.Debug.config`, `Web.Release.config` | XDT transforms (`RemoveAttributes(debug)`) | No Web.config to transform. |
| `Services/web.config` | `<customErrors mode="Off" />` | `AsmxEndpoint` already returns the exception message in the `500 {"Message","StackTrace","ExceptionType"}` envelope. |

## `Services/Code` (task 10)

`Services/Code` is a stray PE32/.NET executable (no extension). It was never referenced by the old csproj and never
compiled; it is not a dependency and no NuGet replacement applies. It is left untouched (the SDK default `None` glob
picks it up as an inert, non-published item).

## Static assets (tasks 11–14)

`Scripts/**` → `wwwroot/scripts/**`, served by the RCL at `/_content/MixERP.Net.Core.Modules.Inventory/scripts/...`
(confirmed in the static web assets discovery manifest: `scripts/TransferRequest.js`,
`scripts/reports/AccountStatement.js`, `scripts/setup/Parties.js`). Load them with absolute URLs (host `<base href="/">`).

| Script | Init function / globals | Notes |
|--------|-------------------------|-------|
| `scripts/TransferRequest.js` | `window.initTransferRequestGrid()`; global `getSelectedItems` | Was the `$(window).load` body. Idempotent: the header row and each body row are decorated once (`data-inventory-decorated`), new rows after a re-render are decorated on the next call. Honours `window.checkListUrlOverride` / `window.reportUrlOverride`. Default URLs are now absolute (`/Modules/Inventory/Confirmation/TransferRequest.mix?TranId=%s`, `/Modules/Inventory/Reports/InventoryTransferRequestReport.mix?TranId=%1$s`). The print/scroll anchors get `href="javascript:void(0);"`. Calling the init also re-asserts this page's `window.getSelectedItems` (AccountStatement.js defines one too). |
| `scripts/reports/AccountStatement.js` | `window.initInventoryAccountStatement()`; global `getSelectedItems`, `loadItems`, `loadStores` | Selectors are resolved lazily. Delegated, once-registered handlers: `#StatementGridView .print.icon` → `/Modules/Inventory/Reports/InventoryAdvice.mix?TranCode=`, `#StoreSelect` blur → `#StoreIdHidden`, `#StatementGridView tr` click → toggle the row checkbox, `#PrintButton` → `/Modules/Inventory/Reports/AccountStatementReport.mix?ItemCode={0}&StoreId={1}&From={2}&To={3}` (was relative). `#PrintButton`/`#StoreSelect` handlers act only when the statement page is present. The init loads items (tranBook "Statement") and stores and creates the cascading pair once per select element, then re-applies `createFlaggedRows` to the current grid. The original bound `.print.icon` page-wide, which also matched the icon inside `#PrintButton` (where it threw, as the button has no row); the delegated handler is scoped to the grid. |
| `scripts/setup/Parties.js` | `updatePartyName`; uses `partyNameParameter` | `#first_name_textbox`/`#middle_name_textbox`/`#last_name_textbox` blur handlers are delegated (`$(document).on("blur", ...)`), registered once, because the Scrud form renders after an interactive click. |

## ASMX services → minimal-API endpoints (tasks 15–53)

The 8 `.asmx` services are static handler classes in their original namespaces
(`MixERP.Net.Core.Modules.Inventory.Services[.Entry]`) with the original method bodies, mapped by
`MixERP.Net.Core.Modules.Inventory.InventoryEndpoints.MapInventoryEndpoints(this IEndpointRouteBuilder)`
(`Services/InventoryEndpoints.cs`) through the Shared `AsmxEndpoint.MapAsmx` (GET+POST, `{"d": value}` /
`500 {"Message","StackTrace","ExceptionType"}`, parameter names matched case-insensitively, antiforgery disabled).
Every endpoint chains `.RequireAuthorization()` (the services sat under the deny-anonymous `Modules/` folder).

* `System.Web.UI.WebControls.ListItem` → `Services/ListItem.cs` (`Text`, `Value`, `Selected=false`, `Enabled=true`,
  WebForms Text/Value fallbacks). `ajaxDataBind`/`bindAjaxData` read `Text`/`Value`.
* `JavaScriptSerializer.Deserialize<dynamic>` → `Services/Entry/JsonRows.cs` (Newtonsoft `JArray`; strings verbatim,
  fractional numbers as decimal; each cell is passed to `Conversion.TryCast*` as the same CLR value JSS produced).
  Adjustment rows are objects (`StoreName/ItemCode/ItemName/UnitName/Quantity`, always Credit); Transfer rows are
  `tableToJSON` arrays (`[0]` "Dr" → Debit, else Credit; `[1..5]`); TransferDelivery/TransferRequest rows are `[0..4]`
  (Debit).
* `IEnumerable` results (`GetCompoundItemDetails`, `GetShippingAddresses`, `TransferDelivery.GetModel`) are materialized
  inside the handler so database errors use the error envelope.
* The `IsAdmin` + `tranId <= 0` → `Warnings.AccessIsDenied` guards (Receive/Authorize/Reject), the
  TransferDelivery.Save guard order (AccessIsDenied → GridViewEmpty → InvalidStore → InvalidShippingCompany), the
  insufficient-stock check (`Errors.InsufficientStockWarning`) and the `Log.Warning(...); throw;` blocks are kept 1:1.

| URL | Handler |
|-----|---------|
| `/Modules/Inventory/Services/ItemData.asmx/CountItemInStock` | `ItemData.CountItemInStock(itemCode, unitId, storeId)` |
| `/Modules/Inventory/Services/ItemData.asmx/GetAgents` | `ItemData.GetAgents()` |
| `/Modules/Inventory/Services/ItemData.asmx/GetItemCodeByItemId` | `ItemData.GetItemCodeByItemId(itemId)` |
| `/Modules/Inventory/Services/ItemData.asmx/GetItems` | `ItemData.GetItems(tranBook)` |
| `/Modules/Inventory/Services/ItemData.asmx/GetPaymentTerms` | `ItemData.GetPaymentTerms()` |
| `/Modules/Inventory/Services/ItemData.asmx/GetPrice` | `ItemData.GetPrice(tranBook, itemCode, partyCode, priceTypeId, unitId)` |
| `/Modules/Inventory/Services/ItemData.asmx/GetPriceTypes` | `ItemData.GetPriceTypes()` |
| `/Modules/Inventory/Services/ItemData.asmx/GetShippers` | `ItemData.GetShippers()` |
| `/Modules/Inventory/Services/ItemData.asmx/GetStores` | `ItemData.GetStores()` |
| `/Modules/Inventory/Services/ItemData.asmx/GetTaxRate` | `ItemData.GetTaxRate(itemCode)` |
| `/Modules/Inventory/Services/ItemData.asmx/GetUnits` | `ItemData.GetUnits(itemCode)` |
| `/Modules/Inventory/Services/ItemData.asmx/IsStockItem` | `ItemData.IsStockItem(itemCode)` |
| `/Modules/Inventory/Services/ItemData.asmx/ItemCodeExists` | `ItemData.ItemCodeExists(itemCode)` |
| `/Modules/Inventory/Services/ItemData.asmx/UnitNameExists` | `ItemData.UnitNameExists(unitName)` |
| `/Modules/Inventory/Services/ItemData.asmx/GetCompoundItemDetails` | `ItemData.GetCompoundItemDetails(compoundItemCode, salesTaxCode, tranBook, storeId, partyCode, priceTypeId)` |
| `/Modules/Inventory/Services/PartyData.asmx/GetAddressByPartyCode` | `PartyData.GetAddressByPartyCode(partyCode)` |
| `/Modules/Inventory/Services/PartyData.asmx/GetParties` | `PartyData.GetParties()` |
| `/Modules/Inventory/Services/PartyData.asmx/GetPartyCodeByPartyId` | `PartyData.GetPartyCodeByPartyId(partyId)` |
| `/Modules/Inventory/Services/PartyData.asmx/GetPartyDue` | `PartyData.GetPartyDue(partyCode)` |
| `/Modules/Inventory/Services/PartyData.asmx/GetPartyView` | `PartyData.GetPartyView(partyCode)` |
| `/Modules/Inventory/Services/PartyData.asmx/GetShippingAddresses` | `PartyData.GetShippingAddresses(partyCode)` |
| `/Modules/Inventory/Services/TransferAcknowledgement.asmx/Receive` | `TransferAcknowledgement.Receive(tranId)` |
| `/Modules/Inventory/Services/TransferAuthorization.asmx/Authorize` | `TransferAuthorization.Authorize(tranId)` |
| `/Modules/Inventory/Services/TransferAuthorization.asmx/Reject` | `TransferAuthorization.Reject(tranId)` |
| `/Modules/Inventory/Services/Entry/Adjustment.asmx/Save` | `Entry.Adjustment.Save(valueDate, referenceNumber, statementReference, models)` |
| `/Modules/Inventory/Services/Entry/Transfer.asmx/Save` | `Entry.Transfer.Save(valueDate, referenceNumber, statementReference, data)` |
| `/Modules/Inventory/Services/Entry/TransferDelivery.asmx/Save` | `Entry.TransferDelivery.Save(valueDate, referenceNumber, statementReference, requestId, sourceStoreId, shipperId, data)` |
| `/Modules/Inventory/Services/Entry/TransferDelivery.asmx/GetModel` | `Entry.TransferDelivery.GetModel(requestId)` |
| `/Modules/Inventory/Services/Entry/TransferRequest.asmx/Save` | `Entry.TransferRequest.Save(valueDate, referenceNumber, statementReference, data)` |

Deleted: `Services/{ItemData,PartyData,TransferAcknowledgement,TransferAuthorization}.asmx(.cs)` and
`Services/Entry/{Adjustment,Transfer,TransferDelivery,TransferRequest}.asmx(.cs)` (replaced by the handlers above).

### Pre-existing gap: `ItemData.asmx/CountItemInStockByUnitName` (task 54)

StockTransactionFactory's `StockTransactionForm.js` (line ~1071) calls
`/Modules/Inventory/Services/ItemData.asmx/CountItemInStockByUnitName`, but the original `ItemData.asmx` never had that
method (the call already failed under WebForms). It is not invented here; the URL stays unmapped (404 instead of the
old ASMX "unknown web method" 500). The client-side failure handling is unchanged.

### No module DI services (task 55)

The module has no injectable services: all data access is static (`Inventory.Data` helpers, `AppUsers`). There is no
`AddInventoryServices`; the host needs no module service registration — only `app.MapInventoryEndpoints();`
(`using MixERP.Net.Core.Modules.Inventory;`). If a later change introduces an injectable service, add
`public static IServiceCollection AddInventoryServices(this IServiceCollection services)` and register it there.

## Root and Entry pages (SPECIALIST 3, tasks 76–86)

| Page (class) | Route | Render mode | Base / marker | Script(s) (`/_content/MixERP.Net.Core.Modules.Inventory/scripts/...`) |
|---|---|---|---|---|
| `Index` | `/Modules/Inventory/Index.mix` | static SSR | `MixERPUserControl` | — (legitimately minimal: the .ascx had only the directive and an empty `OnControlLoad`) |
| `Adjustment` | `/Modules/Inventory/Adjustment.mix` | InteractiveServer | `MixERPUserControl`, `ITransaction` | `Interop.js`, `Adjustment.js` |
| `Transfer` | `/Modules/Inventory/Transfer.mix` | InteractiveServer | `MixERPUserControl` | — (`<StockTransactionView>` in `<ErrorBoundary>`) |
| `TransferRequest` | `/Modules/Inventory/TransferRequest.mix` | InteractiveServer | `TransferRequestListBase` (`ITransaction`) | `Interop.js`, `TransferRequest.js` |
| `TransferAcknowledgement` | `/Modules/Inventory/TransferAcknowledgement.mix` | InteractiveServer | `TransferRequestListBase` | `Interop.js`, `TransferAcknowledgement.js`, `TransferRequest.js` |
| `TransferAuthorization` | `/Modules/Inventory/TransferAuthorization.mix` | InteractiveServer | `TransferRequestListBase` | `Interop.js`, `TransferRequest.js`, `TransferAuthorization.js` |
| `TransferDelivery` | `/Modules/Inventory/TransferDelivery.mix` | InteractiveServer | `TransferRequestListBase` | `Interop.js`, `TransferDelivery.js`, `TransferRequest.js` |
| `Entry.Transfer` | `/Modules/Inventory/Entry/Transfer.mix` | InteractiveServer | `MixERPUserControl`, `ITransaction`, OverridePath `/Modules/Inventory/Transfer.mix` | `entry/Transfer.js` |
| `Entry.TransferDelivery` | `/Modules/Inventory/Entry/TransferDelivery.mix` | InteractiveServer | `MixERPUserControl`, `ITransaction` | `entry/TransferDelivery.js` |
| `Entry.TransferRequest` | `/Modules/Inventory/Entry/TransferRequest.mix` | InteractiveServer | `MixERPUserControl`, `ITransaction`, OverridePath `/Modules/Inventory/TransferRequest.mix` | `entry/TransferRequest.js` |

Decisions:

* **TransferRequestListBase (task 79).** The four list .ascx files all had `Inherits="...Inventory.TransferRequest"`
  (`TransferRequest.ascx.cs`); that code-behind is now `TransferRequestListBase.cs` (`public abstract partial class
  TransferRequestListBase : MixERPUserControl, ITransaction`). The repeated markup lives in
  `TransferRequestListBase.razor` (no `@page`, no markup of its own) as two `RenderFragment`s: `FilterForm`
  (`#FilterDiv`, ten filter fields + the literal "Show" button, as the original `asp:Button Text="Show"`) and `GridArea`
  (`#TransferRequestGridView`, `FlagPopUnder`, `#SelectedValuesHidden`, the GridViewPlaceholder order). Each page passes its
  `AuthorizedTextBox`/`DeliveredTextBox`/`ReceivedTextBox` defaults to the base constructor
  (Request ""/""/"false", Acknowledgement "true"/"true"/"false", Authorization "false"/"false"/"false",
  Delivery "true"/"false"/"false").
  The DateTextBox `OfficeId` setters filled the dates before the first bind; the base computes the same
  `MonthStartDate`/`MonthEndDate` (`DatePersister.GetFrequencyDates(...).ToShortDateString()`) in `OnControlLoad` and binds
  the grid. The DateTextBoxes now also receive `Catalog = AppUsers.GetCurrentUserDB()` (the original markup set none).
  Show and the flag Update read every posted input (`mixerpInventoryReadValues`, `Interop.js`) because jQuery writes the
  date pickers and `#SelectedValuesHidden` without DOM events. `Flag_Updated` keeps the resource/key constants, the
  `CannotCreateFlagTransactionTableNull` guard, `Flags.CreateFlag(...)` and the re-bind.
  The grid is `@key`ed by a bind counter, so every bind renders a fresh table, and `initTransferRequestGrid()` is invoked
  after the first render and after every bind (it prepends the Actions/Select cells with jQuery; Blazor never diffs a
  table it did not render).
* **Page scripts of the list pages.** The overrides (`checkListUrlOverride`/`reportUrlOverride`) are now absolute and set
  at script load (before `initTransferRequestGrid` runs). The Receive / Authorize / Reject / Send clicks are delegated
  `$(document).on("click.<ns>", "#X", ...)` handlers (survive the interactive render that replaces the prerendered DOM).
  Send goes to `/Modules/Inventory/Entry/TransferDelivery.mix?RequestId=` (was relative).
* **Adjustment (task 77).** The imperative control tree is markup (same ids/classes). Show: the OnClientClick
  `ShowButton_ClientClick()` runs first through JS interop (false cancels), then `#StoreHidden` is read through interop;
  storeId 0 → nothing, else `StockItems.ListClosingStock`. An unbound GridView rendered nothing, so the grid is rendered
  only after the first Show. `Grid_RowCreated` (Titles.Get on cells `[0..Count-2)` unless empty/`&nbsp;`, `IsEmptyCell` kept
  public) is attached to `RowDataBound` and limited to the header row: GridView had the header texts at RowCreated (data
  cells were still empty, so only headers were translated), but `MixERPGrid` fills header cells after RowCreated.
  `Adjustment.js`: `initInventoryAdjustment()` (first render: `loadStores()`, Save click, then the grid wiring) and the
  idempotent `initInventoryAdjustmentGrid()` (after every Show: `createControls()` + `.number()` + blur rules); elements are
  resolved when used instead of once at load.
* **Entry pages (tasks 84–86).** `<FormView>` with the original property values + `<input type="hidden" id="ItemIdHidden">`.
  The global `StockAdjustmentFactory_FormvView_SaveButton_Callback()` is in `scripts/entry/*.js` (unchanged bodies).
  `Entry/TransferDelivery`: `RequestId` query (`[SupplyParameterFromQuery]`) → `IsValidStockTransferRequestId`; invalid →
  only `<h1>` with the unencoded `Warnings.AccessIsDenied`. `#ItemIdHidden` was missing from the original
  TransferDelivery.ascx although `ItemPopupUrl` targets it; it is added (as in the two sibling entry pages).
  The `$(document).ready` GetModel preload is `initInventoryTransferDelivery()`, invoked from `OnAfterRenderAsync(firstRender)`;
  it waits (50 ms polling, max 10 s) until FormView.js has (re)bound its `transferGridView` global to the rendered
  `#TransferGridView` (FormView.js is re-delivered in the circuit) and loads the rows once per grid.

## Confirmation and report pages (SPECIALIST 4, tasks 87–95)

| Page (class) | Route | Render mode | Base / layout | Notes |
|---|---|---|---|---|
| `Confirmation.Adjustment` | `/Modules/Inventory/Confirmation/Adjustment.mix` | InteractiveServer | `TransactionCheckListControl`; ctor OverridePath `/Modules/Inventory/Transfer.mix` (directive value, verbatim) | `<Checklist>` with Withdraw/ViewReport/Attachment/PrintGlEntry, GlAdvicePath `~/Modules/Finance/Reports/GLAdviceReport.mix` |
| `Confirmation.Transfer` | `/Modules/Inventory/Confirmation/Transfer.mix` | InteractiveServer | `TransactionCheckListControl`; ctor OverridePath `/Modules/Inventory/Transfer.mix` | Withdraw/ViewReport/Attachment |
| `Confirmation.TransferDelivery` | `/Modules/Inventory/Confirmation/TransferDelivery.mix` | InteractiveServer | `TransactionCheckListControl` (no directive OverridePath) | ViewReport/Attachment, `HideVerificationMessage=true`, no withdraw |
| `Confirmation.TransferRequest` | `/Modules/Inventory/Confirmation/TransferRequest.mix` | InteractiveServer | `TransactionCheckListControl` (no directive OverridePath) | Withdraw/ViewReport/Attachment, `IsStockTransferRequest=true` |
| `Reports.InventoryAdjustmentReport` | `/Modules/Inventory/Reports/InventoryAdjustmentReport.mix` | Interactive, `prerender: false` | `MixERPUserControl`, `@layout MixERPReportMaster`, ctor `RemoveTheme=true` | `@transaction_master_id` ← `TranId`; `Inventory.Adjustment.xml` |
| `Reports.InventoryAdvice` | `/Modules/Inventory/Reports/InventoryAdvice.mix` | same | same | `@TranCode` ← `TranCode`; `Inventory.Advice.xml` |
| `Reports.InventoryTransferDeliveryReport` | `/Modules/Inventory/Reports/InventoryTransferDeliveryReport.mix` | same | same | `@id` ← `TranId`; `Inventory.Transfer.Delivery.xml` |
| `Reports.InventoryTransferReport` | `/Modules/Inventory/Reports/InventoryTransferReport.mix` | same | same | `@transaction_master_id` ← `TranId`; `Inventory.Transfer.xml` |
| `Reports.InventoryTransferRequestReport` | `/Modules/Inventory/Reports/InventoryTransferRequestReport.mix` | same | same | `@id` ← `TranId`; `Inventory.Transfer.Request.xml` |

Decisions:

* **Checklist properties** are passed 1:1 as `<Checklist>` parameters (same values as the imperative code, including the
  `~/` report/GL paths that the component resolves against `NavigationManager.BaseUri`). `UserId` =
  `AppUsers.GetCurrent().View.UserId.ToInt()` in `OnControlLoad`; `RestrictedTransactionMode=@IsRestrictedMode`.
  Interactive because the checklist's e-mail and withdraw handlers need a circuit. The `TransactionCheckListControl` base
  keeps `ValidDateRequest = Disabled`.
* **Adjustment AddNewPath** `/Modules/Inventory/Entry/Adjustment.mix` is kept verbatim: the module never had an
  `Entry/Adjustment` page (the adjustment entry is `/Modules/Inventory/Adjustment.mix`), so the "Add New" link targets a
  missing route exactly as before. The directive `OverridePath="/Modules/Inventory/Transfer.mix"` of Confirmation/Adjustment
  is also kept verbatim (menu highlighting), while the checklist's own OverridePath is `/Modules/Inventory/Adjustment.mix`.
* **Report pages**: `Page.Request["X"]` → `[SupplyParameterFromQuery]` string (assigned before `OnControlLoad`; null when
  missing, as before). The single parameter list is added twice (`new List<...> { list, list }` = 2 datasources, same
  instance as the original). `prerender: false` follows the host `ReportViewer.razor` precedent (no SectionContent, so the
  report queries and its registered scripts run once in the circuit).

## Account statement pages (SPECIALIST 5, tasks 96–97)

| Page (class) | Route | Render mode | Base / layout | Notes |
|---|---|---|---|---|
| `Reports.AccountStatementReport` | `/Modules/Inventory/Reports/AccountStatementReport.mix` | Interactive, `prerender: false` | `MixERPUserControl`, `@layout MixERPReportMaster`, ctor `RemoveTheme=true` | 2 datasources: `{@ItemCode}` and `{@From, @To, @UserId, @ItemCode, @StoreId}` (UserId/StoreId invariant strings), `RunningTotalText=Titles.RunningTotal`, `Inventory.AccountStatement.xml` |
| `Reports.AccountStatement` | `/Modules/Inventory/Reports/AccountStatement.mix` | InteractiveServer | `MixERPUserControl` (BackendMaster) | `Interop.js`, `reports/AccountStatement.js`; `styles/reports/AccountStatement.css` in `StyleSheetContentPlaceholder` |

Decisions:

* **AccountStatementReport**: `Page.Request["ItemCode"|"From"|"To"|"StoreId"]` → `[SupplyParameterFromQuery]` strings
  (`Conversion.TryCastDate`/`TryCastInteger` as before). The two `AddParameterToCollection` calls → `Parameters` list
  `{ parameter1, parameter2 }` in the same order.
* **AccountStatement markup**: the imperative tree (CreateHeader, CreateTopPanel, CreateTabs, CreateFlagPanel) is
  markup with the same ids/classes (`#FlagButton`, `#PrintButton`, `#SelectedValuesHidden`, `#StoreIdHidden`,
  `#ItemCodeInputText`, `#ItemSelect`, `#StoreSelect`, `#FromDateTextBox`/`#ToDateTextBox` (FiscalYearStart/EndDate),
  `#ShowButton`, `#StatementGridView`, `#AccountOverViewGrid`, `#FlagPopUnder`). The tab anchors keep no `href` (HtmlAnchor
  without HRef). The inline `<style>` is the module css `wwwroot/styles/reports/AccountStatement.css`.
  The calendar icons are rendered inside the `ui icon input` wrapper (the original built the icon in GetDateField but never
  added it to the tree; the checklist asks for it and it only opens the datepicker).
* **Grid**: `MixERPGridView AutoGenerateColumns=false` with the action template (`<i class="icon print"
  onclick="showPreview(this);">`, verbatim), the `GridViewHelper.GridViewSelectTemplate` checkbox column (`Titles.Select`)
  and the 11 bound fields (`{0:d}`, `{0:N}` + `text right`, FlagBg/FlagFg with empty headers).
  `GridViewHelper.AddDataBoundControl` targets `GridColumn`, so a private equivalent builds `MixERPGridColumn`s.
  An unbound grid rendered nothing → the grid renders only after the first successful bind (a skipped bind keeps the
  previous rows, as GridView view state did). The header goes into `<thead>` (StatementGridViewDataBound) by the grid
  itself. The grid is `@key`ed by a bind counter; `initInventoryAccountStatement()` runs after the first render and after
  every bind (createFlaggedRows on the fresh table; items/stores/cascading pair once per select; Semantic UI tabs once
  per item — mixerp-core initialised them only on document ready).
* **Postback semantics**: Show and the flag Update first read `#ItemCodeInputText`, the date inputs, `#StoreIdHidden` and
  `#SelectedValuesHidden` through `mixerpInventoryReadValues` (jQuery writes them without DOM events) and use those
  values. The AutoInitialize query values (ItemCode, or ItemId → `Items.GetItemCodeByItemId`; From/To →
  `ToShortDateString`) are applied only on the initial load: in WebForms OnControlLoad ran during the page's Init phase,
  before the posted form values were applied, so on a postback the user's inputs won. BindGridView keeps its guards (blank item code / store id 0 → no bind).
  `Flag_Updated`: resource `account_statement`, key `transaction_code`, the raw comma-split string values (no int filter),
  `Flags.CreateFlag`, then rebind + overview.
* **Item overview**: `Factory.Get<ItemView>(catalog, "SELECT * FROM core.item_view WHERE item_code=@0", itemCode)`;
  header = item name, 10 definition rows. The values are HTML-encoded by Razor (the WebForms `TableCell.Text`/`Literal`
  wrote them raw — encoding avoids stored-XSS through item master data; plain text renders identically).

## Worker: parity sweeps, complete route table and host wiring (tasks 98–106)

### Complete route table (39 pages; every page has `@attribute [Authorize]`)

| Route | Component | Layout | Render mode |
|-------|-----------|--------|-------------|
| `/Modules/Inventory/Adjustment.mix` | `Adjustment.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Confirmation/Adjustment.mix` | `Confirmation/Adjustment.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Confirmation/Transfer.mix` | `Confirmation/Transfer.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Confirmation/TransferDelivery.mix` | `Confirmation/TransferDelivery.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Confirmation/TransferRequest.mix` | `Confirmation/TransferRequest.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Entry/Transfer.mix` | `Entry/Transfer.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Entry/TransferDelivery.mix` | `Entry/TransferDelivery.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Entry/TransferRequest.mix` | `Entry/TransferRequest.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Index.mix` | `Index.razor` | BackendMaster (default) | static SSR |
| `/Modules/Inventory/Reports/AccountStatement.mix` | `Reports/AccountStatement.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Reports/AccountStatementReport.mix` | `Reports/AccountStatementReport.razor` | MixERPReportMaster | @(new InteractiveServerRenderMode(prerender: false)) |
| `/Modules/Inventory/Reports/InventoryAdjustmentReport.mix` | `Reports/InventoryAdjustmentReport.razor` | MixERPReportMaster | @(new InteractiveServerRenderMode(prerender: false)) |
| `/Modules/Inventory/Reports/InventoryAdvice.mix` | `Reports/InventoryAdvice.razor` | MixERPReportMaster | @(new InteractiveServerRenderMode(prerender: false)) |
| `/Modules/Inventory/Reports/InventoryTransferDeliveryReport.mix` | `Reports/InventoryTransferDeliveryReport.razor` | MixERPReportMaster | @(new InteractiveServerRenderMode(prerender: false)) |
| `/Modules/Inventory/Reports/InventoryTransferReport.mix` | `Reports/InventoryTransferReport.razor` | MixERPReportMaster | @(new InteractiveServerRenderMode(prerender: false)) |
| `/Modules/Inventory/Reports/InventoryTransferRequestReport.mix` | `Reports/InventoryTransferRequestReport.razor` | MixERPReportMaster | @(new InteractiveServerRenderMode(prerender: false)) |
| `/Modules/Inventory/Setup/Brands.mix` | `Setup/Brands.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/CUOM.mix` | `Setup/CUOM.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/CompoundItemDetails.mix` | `Setup/CompoundItemDetails.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/CompoundItems.mix` | `Setup/CompoundItems.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/CostPrices.mix` | `Setup/CostPrices.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/ItemGroups.mix` | `Setup/ItemGroups.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/ItemTypes.mix` | `Setup/ItemTypes.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/Items.mix` | `Setup/Items.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/ItemsPopup.mix` | `Setup/ItemsPopup.razor` | MixERPBlankMaster | InteractiveServer |
| `/Modules/Inventory/Setup/Parties.mix` | `Setup/Parties.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/PartiesPopup.mix` | `Setup/PartiesPopup.razor` | MixERPBlankMaster | InteractiveServer |
| `/Modules/Inventory/Setup/PartyTypes.mix` | `Setup/PartyTypes.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/SellingPrices.mix` | `Setup/SellingPrices.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/Shippers.mix` | `Setup/Shippers.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/ShippingAddresses.mix` | `Setup/ShippingAddresses.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/StoreTypes.mix` | `Setup/StoreTypes.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/Stores.mix` | `Setup/Stores.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Setup/UOM.mix` | `Setup/UOM.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/Transfer.mix` | `Transfer.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/TransferAcknowledgement.mix` | `TransferAcknowledgement.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/TransferAuthorization.mix` | `TransferAuthorization.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/TransferDelivery.mix` | `TransferDelivery.razor` | BackendMaster (default) | InteractiveServer |
| `/Modules/Inventory/TransferRequest.mix` | `TransferRequest.razor` | BackendMaster (default) | InteractiveServer |

(Layouts not shown via `@layout` are the Shared default `BackendMaster`; Setup popups use `MixERPBlankMaster`, report
viewers `MixERPReportMaster`.)

### Auth parity (tasks 98–101)

* 39 `@page` components, 39 `@attribute [Authorize]` (the old `Modules/web.config` denied anonymous users).
* 29 `MapAsmx` routes, each chained with `.RequireAuthorization()`; none anonymous.
* `IsAdmin` + `Warnings.AccessIsDenied` guards kept in `TransferAcknowledgement.Receive`, `TransferAuthorization.Authorize`
  / `Reject`; the `tranId`/`requestId <= 0` AccessIsDenied guards kept in Receive/Authorize/Reject,
  `Entry/TransferDelivery.Save`/`GetModel` and the `Entry/TransferDelivery` page.
* `ITransaction` marker kept on Adjustment, Entry/Transfer, Entry/TransferDelivery, Entry/TransferRequest and (through
  `TransferRequestListBase`) the 4 transfer list pages; the 4 Confirmation pages inherit `TransactionCheckListControl`
  and pass `RestrictedTransactionMode=IsRestrictedMode`. No page overrides AccessLevel.

### Background jobs / startup tasks / caches (task 102)

None. The module had no Global.asax, timers, hubs, `HttpRuntime.Cache` use or startup code.

### Localization (tasks 103–104)

Server: every `Titles.*`, `Labels.PartyDescription`, `Warnings.*` and `Errors.InsufficientStockWarning` reference is kept
through `MixERP.Net.i18n.Resources` (the dynamic `Titles.Get(cellText)` header translation is in `Adjustment.razor`).
Client: the moved scripts keep the identical set of `Resources.Titles/Warnings/Questions/Labels/Errors.*()` calls as the
original markup/scripts (verified by diffing the call set against the baseline), served by the host `Resources.js`.

### Endpoint extension methods (for the host wiring step)

* `MixERP.Net.Core.Modules.Inventory.InventoryEndpoints.MapInventoryEndpoints(this IEndpointRouteBuilder)` — maps all 29
  routes. `MapInventoryServices(this IEndpointRouteBuilder)` is the contract-(d)-named alias; call ONE of them.
* No `AddInventoryServices(this IServiceCollection)`: the module registers nothing.

### Host wiring snippet (final wiring step — the host is NOT edited by this module step)

1. `MixERP.Net.FrontEnd.csproj` (MODULE WIRING POINT):
   `<ProjectReference Include="Modules\Inventory\MixERP.Net.Core.Modules.Inventory.csproj" />`
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies` += `typeof(MixERP.Net.Core.Modules.Inventory.Index).Assembly`
   (drives Router `AdditionalAssemblies`, `MapRazorComponents().AddAdditionalAssemblies(...)` and `WidgetRegistry`).
3. `Program.cs` MODULE WIRING POINT (endpoints): `using MixERP.Net.Core.Modules.Inventory;` + `app.MapInventoryEndpoints();`
   (no services call needed).
4. Publish: `Reports/Source/*.xml`, `SQL/*.sql` and `Package.xml` are published (via the module csproj `Link` items) to
   `Modules/Inventory/...` under the host content root, where `ReportEngine` resolves `~/Modules/Inventory/Reports/Source/*.xml`.
   Static scripts/styles are served at `/_content/MixERP.Net.Core.Modules.Inventory/...` (host `UseStaticFiles`/`MapStaticAssets`).

### Legacy sweep (task 106)

No `.ascx`, `.ascx.cs`, `.designer.cs`, `.asmx`, `.asmx.cs`, `web.config`, `Web.*.config` or `packages.config` remains;
`Scripts/` moved to `wwwroot/scripts/`. `Services/Code` (stray binary, see task 10) is the only non-source leftover.
