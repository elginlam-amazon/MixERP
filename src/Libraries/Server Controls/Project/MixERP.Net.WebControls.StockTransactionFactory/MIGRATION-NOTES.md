# MixERP.Net.WebControls.StockTransactionFactory — migration notes

.NET Framework 4.5.1 WebForms server-control library → `net10.0` Razor class library (`Microsoft.NET.Sdk.Razor`).
The `StockTransactionForm` `CompositeControl` is now a Blazor component (`StockTransactionForm.razor` +
the partial classes under `Control/**`). Every original partial-class file and method still exists; the
WebForms controls (`HtmlGenericControl`, `HtmlTable`, `Table`, `HtmlInputText`, `HtmlSelect`, `HiddenField` …)
are now `TagBuilder`s, and the two child controls (`DateTextBox`, `Attachment`) are embedded components.

## Old → new API

| Before (WebForms) | After (Blazor) |
|---|---|
| `var f = new StockTransactionForm(); f.Book = TranBook.Sales; f.SubBook = SubTranBook.Direct; f.Text = Titles.DirectSales; f.ShowPriceTypes = true; … f.Catalog = AppUsers.GetCurrentUserDB(); f.OfficeId = …; Placeholder1.Controls.Add(f);` | `<StockTransactionForm ID="DirectSales" Book="TranBook.Sales" SubBook="SubTranBook.Direct" Text="@Titles.DirectSales" ShowPriceTypes="true" ShowPaymentTerms="true" ShowShippingInformation="true" ShowSalesAgents="true" ShowTransactionType="true" ShowStore="true" ShowCostCenter="true" ShowSalesType="true" VerifyStock="true" Catalog="@catalog" OfficeId="@officeId" />` |
| `Control.ID` | `[Parameter] ID` (session key removed on first render, as before) |
| `public string GetTranBook()` | unchanged |
| `CollectionHelper.GetAttachmentCollection(string json)` | unchanged signature (Newtonsoft instead of `JavaScriptSerializer`; null/empty input → empty collection) |
| `CollectionHelper.GetStockMasterDetailCollection(string json, int storeId)` | unchanged signature (Newtonsoft instead of `JavaScriptSerializer`, non-integer numbers parsed as `decimal` as before; null input still throws) |

All 14 public `Show*`/`Book`/`SubBook`/`Text`/`VerifyStock`/`OfficeId`/`Catalog` properties are `[Parameter]`s with the same
names and types.

Removed attributes: `[ToolboxData]` (VS designer only), `[assembly: WebResource]` (replaced by the embedded-script endpoint
and the RCL static web asset), `[AspNetHostingPermission]` (Code Access Security does not exist on .NET).

## Static id contract (StockTransactionForm.js selects by these)

Ids (and `name` = id for inputs, selects, textareas and hidden fields) are rendered exactly as before
(the FrontEnd used `clientIDMode="Static"`):

- Top form: `DateTextBox` (component), `StoreSelect`, `PartyCodeInputText` (title F2), `PartySelect` (title F2),
  `PriceTypeSelect`, `ReferenceNumberInputText` (maxlength 24), `CashTransactionDiv` / `CashTransactionInputCheckBox`
  (checked), `PaymentTermSelect`, `ShippingAddressInfoDiv`, `ShippingCompanySelect`, `ShippingAddressSelect`,
  `SalesTypeDiv`, `SalesTypeSelect` (options `1`/`0`).
- Grid: `ProductGridView` (thead header row; tbody `ui footer-row form` row) with `ItemCodeInputText`, `ItemSelect`,
  `QuantityInputText` (value 1), `UnitSelect`, `PriceInputText`, `AmountInputText`, `DiscountInputText`,
  `ShippingChargeInputText` (readonly unless ShowShippingInformation), `SubTotalInputText`, `TaxSelect`, `TaxInputText`,
  `AddButton`.
- `ErrorLabel`, `attachmentToggler`, `attachment` (contains the Attachment component), `ErrorLabelBottom`.
- Bottom form: `ShippingAddressDiv` / `ShippingAddressTextArea`, `RunningTotalInputText`, `TaxTotalInputText`,
  `GrandTotalInputText`, `CostCenterDiv` / `CostCenterSelect`, `SalespersonDiv` / `SalesPersonSelect`,
  `StatementReferenceTextArea`, `SaveButton`.
- Hidden fields (order kept): `ItemCodeHidden`, `ItemIdHidden`, `ModeHiddenField`, `PartyCodeHidden`, `PartyIdHidden`,
  `ProductGridViewDataHidden`, `PriceTypeIdHidden`, `TranIdCollectionHiddenField`, `UnitIdHidden`, `UnitNameHidden`,
  `StoreIdHidden`, `ShipperIdHidden`, `ShippingAddressCodeHidden`, `SalesPersonIdHidden`.

Kept original quirks (not fixed, on purpose):
- The Grand Total label points at `for="GrandTotalInputTextInputText"` (the input id is `GrandTotalInputText`).
- `GetSalesTypes()` is evaluated while the form is created, before `LoadValuesFromSession()`, so (as in the original) it
  sees the default `MergeModel` and never pre-selects "Non-taxable" from a merge.

## Client assets

- Script: embedded resource `MixERP.Net.WebControls.StockTransactionFactory.Includes.Script.StockTransactionForm.js`
  (same manifest name as the old WebResource), served at
  `GET /_mixerp/scripts/MixERP.Net.WebControls.StockTransactionFactory/MixERP.Net.WebControls.StockTransactionFactory.Includes.Script.StockTransactionForm.js`
  by `MapCommonEmbeddedScripts()` and registered through `ClientPageRegistry` (key `StockTransactionForm`), followed by the
  variables script (key `StockTransactionForm_Vars`: `isSales`, `tranBook`, `verifyStock`). Static rendering emits them
  through the layout's `RenderScripts()`; interactive rendering executes them in `OnAfterRenderAsync` via `FlushAsync`.
- Re-mount: when a second form is rendered in the same circuit, the registry does not deliver the script again, so the
  component re-declares the variables and re-loads the script with a fresh `<script src>`; `addShortcuts()` now calls
  `shortcut.remove(combo)` before each `shortcut.add(combo, …)` so the global keyboard shortcuts are not registered twice.
- Stylesheet: moved from the embedded `Includes/Style/StockTransactionFactory.css` to the RCL static web asset
  `wwwroot/css/StockTransactionFactory.css`, served at
  `_content/MixERP.Net.WebControls.StockTransactionFactory/css/StockTransactionFactory.css` and linked through
  `<HeadContent>` (formerly `Page.Header.Controls.Add(HtmlLink)`).
- `Includes/Script/src/variables.js` (empty) is kept as a `None` item.

## Session contract

- `"Product"`: `MergeModel` written by `MixERP.Net.WebControls.StockTransactionView/Control/Merger.cs`. Session values are now
  JSON (`SessionHelper`), so the producer must write `SessionHelper.AddSessionKey("Product", model)`. Newtonsoft fills the
  getter-only `View`/`TransactionIdCollection` collections on deserialize (verified by round-trip).
- `"StockTransactionFactory"`: the merged `Collection<ProductDetail>` (summated by `SummateProducts`).
- Parameters: the original rebuilt its children on every request. When a parent passes new parameter values to the same
  component instance, the form is recreated with them (keeping the values already loaded) and its script is re-run.
- Read-then-clear: `LoadValuesFromSession` → `BindGridView` → `ClearSession` on the first render, exactly as before.
- Prerender → interactive: the session only exists during the HTTP request, and it is cleared after the read, so the loaded
  values (all hidden/input values, the statement reference, `ProductGridViewDataHidden` and the attachment catalog) are carried
  to the interactive render with `PersistentComponentState` (key `MixERP.StockTransactionForm.<ID>`).
- The attachment catalog is `AppUsers.GetCurrentUserDB()` during a request; without a request (interactive navigation) the
  form's `Catalog` parameter, which the hosts set to the same value, is used.

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>()`, `AddDistributedMemoryCache()` + `AddSession()` / `app.UseSession()`,
  `AddHttpContextAccessor()` + `HttpContextProvider.Configure(...)`.
- `app.MapCommonEmbeddedScripts()`, `app.MapI18nResources()` (`/Resources.js`: `Resources.Warnings.*`, `Resources.Titles.*`),
  `app.MapAttachmentFactoryEndpoints()` (for the embedded Attachment).
- `<HeadOutlet />` in App.razor (needed by `<HeadContent>`), `UseStaticFiles()`/`MapStaticAssets()` for `_content/…`,
  and the layout's `RenderScripts()` for static rendering.
- Enhanced navigation: when the form is rendered statically, its scripts are emitted by the layout's `RenderScripts()`,
  and Blazor's enhanced navigation does not execute `<script>` elements it patches into the page. The Sales/Purchase entry
  pages must therefore either run in an interactive render mode (the component then executes its scripts through
  `ClientPageRegistry.FlushAsync`) or be reached with a full page load (`data-enhance-nav="false"` on the links, or
  `NavigationManager.NavigateTo(url, forceLoad: true)`, as `StockTransactionView`'s Merger already does).
- The layout loads jQuery, shortcut.js and the MixERP common scripts (`ajaxDataBind`, `getAjax`, `tableToJSON`, `showWindow`, …).
- The ASMX data services the script calls must stay routable in FrontEnd: `/Modules/Inventory/Services/ItemData.asmx/*`,
  `/Modules/Inventory/Services/PartyData.asmx/*`, `/Modules/Finance/Services/AccountData.asmx/GetCostCenters`,
  `/Modules/BackOffice/Services/TaxData.asmx/GetSalesTaxes`.
- RCL wiring: the component has no `@page`, so no Router `AdditionalAssemblies` / `AddAdditionalAssemblies` entry is needed,
  and the library has no `Map*` endpoint extension of its own. The host gets the `_content/` asset and the embedded script by
  referencing this RCL (transitively through the Sales/Purchase modules).

## Consumers to adapt (in their own migration steps)

- FrontEnd `Modules/Sales/Entry/{DirectSales,Quotation,Order,Delivery,Return}.ascx.cs` and
  `Modules/Purchase/Entry/{DirectPurchase,Order,GRN,Return}.ascx.cs`: replace `new StockTransactionForm{…}` +
  `Placeholder1.Controls.Add` with the component markup above.
- Sales/Purchase (and Finance/BackOffice) `Services/Entry/*.asmx.cs`: `CollectionHelper` signatures are unchanged.
- `MixERP.Net.WebControls.StockTransactionView/Control/Merger.cs`: write `SessionHelper.AddSessionKey("Product", model)`.

## Parity

- Routes/endpoints: none of its own (no `.ashx`/`.asmx`/`@page`/minimal API).
- Background jobs / startup tasks / cache invalidation: none.
- Authorization: none of its own; it relies on a signed-in session (`AppUsers.GetCurrentUserDB()`) and the consumer-supplied
  `Catalog`/`OfficeId`, and inherits the host page's authorization.
- Localization: server-side `Titles.*` are read at render time (current UI culture); client-side texts come from `/Resources.js`.

## Cross-project fix

`MixERP.Net.WebControls.AttachmentFactory.Attachment` has a convenience `Attachment(string catalog)` constructor next to the
parameterless one; the Blazor component activator (ActivatorUtilities) rejected the type as ambiguous when it was embedded
as a child component. The parameterless constructor is now marked `[ActivatorUtilitiesConstructor]`.
