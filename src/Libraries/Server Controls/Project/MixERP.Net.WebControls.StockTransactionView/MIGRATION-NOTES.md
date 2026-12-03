# MixERP.Net.WebControls.StockTransactionViewFactory — migration notes

.NET Framework 4.5.1 WebForms server control → net10.0 Razor class library (`Microsoft.NET.Sdk.Razor`), Blazor Server.

## API: old → new

| Before (WebForms) | After (Blazor) |
|---|---|
| `public sealed partial class StockTransactionView : CompositeControl` | `StockTransactionView.razor` + `public sealed partial class StockTransactionView : ComponentBase, IDisposable` |
| 20 public properties (AddNewUrl, Catalog, Book, ChecklistUrl, PreviewUrl, ShowMergeToDeliveryButton, MergeToDeliveryButtonUrl, ShowMergeToGRNButton, MergeToGRNButtonUrl, ShowMergeToOrderButton, MergeToOrderButtonUrl, SubBook, Text, DbTableName, PrimaryKey, IsNonGlTransaction, ShowReturnButton, ReturnButtonUrl, UserId, OfficeId) | the same names and types as `[Parameter]`s |
| `new StockTransactionView { ... }; Placeholder1.Controls.Add(view);` | `<StockTransactionView Text="..." Book="TranBook.Sales" SubBook="SubTranBook.Direct" Catalog="@catalog" OfficeId="@officeId" UserId="@userId" ... />` in an `InteractiveServer` component |
| `GridViewColumnHelper.AddColumns(GridView grid, SubTranBook book)` | `GridViewColumnHelper.AddColumns(IList<MixERPGridColumn> grid, SubTranBook book)` (same name, order and conditions) |
| `StockTransactionViewActionTemplate : ITemplate` / `StockTransactionViewSelectTemplate : ITemplate` (`InstantiateIn(Control)`) | the same public classes, `InstantiateIn(int rowIndex)` returns a `RenderFragment`; the action template exposes `ChecklistAnchorHref` / `PrintAnchorOnClick` (the former `FindControl("ChecklistAnchor"/"PrintAnchor")` targets) |
| `FlagControl.Updated += Flag_Updated` (event) | `<FlagControl Updated="Flag_Updated" />` (`EventCallback<FlagUpdatedEventArgs>`) |
| `Helpers.Flags.CreateFlag(...)` | unchanged |

## Removed

- `[ToolboxData]` (designer only).
- `[AspNetHostingPermission(SecurityAction.Demand, Level = Minimal)]` on `AddJavascript` and `using System.Security.Permissions`: Code Access Security does not exist on .NET Core. It was a CAS demand, not an authorization rule.
- `[assembly: WebResource(... StockTransactionView.js, PerformSubstitution = true)]`: the script is an `EmbeddedResource` with the explicit `LogicalName` `MixERP.Net.WebControls.StockTransactionViewFactory.StockTransactionView.js` and is served by Common's `MapCommonEmbeddedScripts()` at `/_mixerp/scripts/MixERP.Net.WebControls.StockTransactionViewFactory/MixERP.Net.WebControls.StockTransactionViewFactory.StockTransactionView.js`. The script contained no `<%= WebResource %>` tokens, so dropping PerformSubstitution changes nothing.
- `app.config`: it only held an empty `<assemblyBinding>`; binding redirects do not apply on .NET 10.
- `RecreateChildControls()` / `Render(HtmlTextWriter)` / the private `PlaceHolder placeHolder`: Blazor renders the component's markup directly; there is no placeholder container.
- References `System.Web`, `System.Drawing` (unused) and the in-box `System*`/`Microsoft.CSharp` references. The `MixERP.net.Common` project reference path was case-fixed to `MixERP.Net.Common` (Linux).

## File → markup mapping

| Original file | Now |
|---|---|
| `Control/Control.cs` (`CreateChildControls`) | markup order in `StockTransactionView.razor`; `OnInitialized` (AddJavascript), `OnParametersSet` (initial dates + `LoadGridView`), `OnAfterRenderAsync` (script flush / re-init) |
| `Control/Title.cs` (`CreateTitle`) | `<h2>@Text</h2>` in the .razor (file deleted; it only built markup) |
| `Control/Buttons.cs` (`CreateButtons`) | `<div class="basic ui buttons">` in the .razor; the file now holds the shared postback sequence (`BeginPostBackAsync`, `RunClientClickAsync`) |
| `Control/Buttons/PrintButton.cs` | `<input type="button" id="PrintButton" ...>` in the .razor (file deleted; it only built markup; StockTransactionView.js binds the click) |
| `Control/Buttons/FlagButton.cs` | markup in the .razor; the file holds the `FlagButton` id shared with the FlagControl `AssociatedControlId` |
| `Control/Buttons/AddButton.cs` | markup in the .razor; the file holds the visibility rule and the `window.location='...'` onclick |
| `Control/Buttons/MergeTo*Button.cs`, `ReturnButton.cs` | markup in the .razor; the files hold the ported click handlers |
| `Control/ErrorLabel.cs` | `<div class="big error">` in the .razor; the file holds the label text and its reset |
| `Control/Form.cs` (`CreateFilterSegment`) | `#FilterDiv` segment in the .razor; the file holds the date validation (CausesValidation) |
| `Control/Form/*.cs` | the field markup in the .razor; each file holds the field's value and its `HtmlInputText.Value` semantics (empty string), the date files hold the initial date |
| `Control/Grid.cs` (`AddGridView`) | `<MixERPGridView>` in the .razor; RowCreated/RowDataBound/LoadGridView in the file |
| `Control/Flag.cs` (`AddFlag`) | `<FlagControl>` in the .razor; `Flag_Updated` in the file |
| `Control/HiddenFields.cs` | `<input type="hidden" id="SelectedValuesHidden">` in the .razor; `GetSelectedValues` + `ReadSelectedValuesAsync` in the file |
| `Control/IDisposable.cs` | component state + `IDisposable` |

## Behaviour notes

- **Static ids and column order** (the host used `clientIDMode="Static"`): FilterDiv, DateFromDateTextBox, DateToDateTextBox, OfficeTextBox, PartyTextBox, PriceTypeTextBox (not for Receipt), UserTextBox, ReferenceNumberTextBox, StatementReferenceTextBox, ShowButton, AddNewButton, MergeToOrderButton, MergeToDeliveryButton, MergeToGRNButton, ReturnButton, FlagButton, PrintButton, ProductViewGridView, FlagPopUnder, SelectedValuesHidden, and the per-row `ProductViewGridView_{ChecklistAnchor|PrintAnchor|SelectCheckBox}_{rowIndex}`. Grid columns: Actions, Select (JS column 2), Id (JS column 3), ValueDate, Office, ReferenceNumber, Party, [PriceType], Amount, TransactionTs, User, StatementReference, [book], FlagBackgroundColor, FlagForegroundColor (always last; `createFlaggedRows` uses them). The Actions header keeps `width:90px` through a `<style>` rule.
- **Client pre-checks**: the merge/return buttons evaluate `if(!getSelectedItems()){return false;};` in the browser before the server handler (a `false` result cancels, like the WebForms OnClientClick); then the two DateTextBoxes are validated (CausesValidation); then the selection is read from `#SelectedValuesHidden` (the posted-back HiddenField value). Show validates the dates first. Every server action starts with an empty error label, as a postback did.
- **Postback parity**: like CreateChildControls on every postback, each server action (merge/return buttons) re-loads the grid with the current filter values after the client checks pass, and before the handler runs (so a merge that fails validation shows the refreshed grid and the error, as before).
- **Date inputs**: the jQuery UI date picker and the `.date` keyboard shortcuts set the input value through jQuery (no native change event, so Blazor's binding is not notified). Before validating and loading, the component reads `#DateFromDateTextBox` / `#DateToDateTextBox` from the page and pushes changed values into the DateTextBoxes, exactly as a postback always carried the current input values. (A root fix in Common — dispatching a native `change` event from the date picker `onSelect` and the `.date` blur handler — would benefit every DateTextBox consumer.)
- **Errors**: the original handlers throw (`Exception(Warnings.CannotMergeUrlNull)`, `MixERPException` for the return URL and the flag table/key). In Blazor Server an unhandled handler exception ends the circuit (the page needs a reload) instead of showing the error page; the host should wrap its content in an `<ErrorBoundary>` to show the error in place.
- **JS interop**: the OnClientClick guard, the hidden-field/date reads and the re-init call go through `eval`, as FlagControl does (the OnClientClick text is evaluated as a function body). A Content-Security-Policy without `unsafe-eval` requires exposing these as named functions.
- **Script re-binding**: the grid wrapper is keyed by a load counter, so every bind renders fresh table DOM. `StockTransactionView.js` now wraps the print-button click, `updateFlagColor()` and the row toggle into `stockTransactionViewInit()` (namespaced `.stv` handlers, never doubled). It runs on document ready and the component calls it after every re-bind. The rest of the script is unchanged, including the original `.foucs()` typo in the ALT+O shortcut (kept as original behaviour).
- **Initial dates**: the component computes the filter dates the way the DateTextBox OfficeId setter did (`DatePersister.GetFrequencyDates(Catalog, OfficeId)` → FiscalYearStartDate / MonthEndDate `.ToShortDateString()`; nothing when OfficeId is 0), so the first `LoadGridView` uses the same dates as WebForms.
- **URLs**: `~/` URLs are resolved against the application path base (Common's `PageUtility.ResolveUrl`, falling back to the circuit's `NavigationManager.BaseUri`). Outbound navigations preserved: AddNewUrl (client `window.location`), PreviewUrl?TranId= (`showWindow`), ChecklistUrl?TranId= (href), Merge*Url (after the session hand-off), ReturnButtonUrl?TranId= (forced navigation), `/Reports/Print.html` and `/Reports/Assets/Header.aspx` (JS print literals — the FrontEnd migration must keep these URLs or update the literals).

## Merge hand-off (replaces `HttpContext.Current.Session["Product"] = model; Response.Redirect(link)`)

A Blazor circuit event has no HTTP request, so neither session nor response is available. `Merge` stores the model in `MergeHandoffStore` (in-process; 128-bit random token from `RandomNumberGenerator`, single use, 5-minute expiry, expired entries purged on every add) together with the resolved local target URL, then navigates (forced load) to `GET /_mixerp/stock-transaction-view/merge/{token}`. That endpoint takes and removes the entry (unknown/expired → 404), refuses a non-local target (400), writes the model to the session under **"Product"** as JSON (the `SessionHelper.AddSessionKey` format; 500 with a logged error when session state is not enabled), sets `Cache-Control: no-store` and redirects (302). The token never carries a URL from the query string. When the host cascades ASP.NET Core authentication state (`AddCascadingAuthenticationState`), the token is bound to the issuing user's name and the endpoint redeems it only for the same authenticated user (otherwise 404).

## Host contract (FrontEnd)

- Services: `AddScoped<ClientPageRegistry>()`, `AddHttpContextAccessor()`, `AddDistributedMemoryCache()` + `AddSession()`, `AddRazorComponents().AddInteractiveServerComponents()`.
- Pipeline: `app.UseSession()` **before** `app.MapStockTransactionViewEndpoints()`; `app.MapCommonEmbeddedScripts()`.
- Render the component with `@rendermode InteractiveServer` (server click handlers and the embedded FlagControl need a circuit). Sticky sessions are required for multi-instance hosting (Blazor Server needs them anyway, and the hand-off store is in-process).
- Authorization: the control has no authorization rule of its own; the component and the hand-off endpoint inherit the host's policies. Apply the host's authenticated-user policy to `/_mixerp/stock-transaction-view` (e.g. the fallback policy).
- Host script globals used by StockTransactionView.js: jQuery, `$.notify`, `shortcut`, `printGridView`, `createFlaggedRows`, `getSelectedCheckBoxItemIds`, `toogleSelection`, `showWindow`/colorbox, `popUnder`, `now`, `user`, `office`, `getTotalColumns`, and the i18n `Resources.js` (`Resources.Titles.NothingSelected()`).

## Consumers

- The 11 FrontEnd module user controls (Sales: DirectSales, Return, Delivery, Quotation, Receipt, Order; Inventory: Transfer; Purchase: GRN, Return, Order, DirectPurchase) change from `new StockTransactionView { ... }` + `Placeholder1.Controls.Add(view)` to `<StockTransactionView ... />` with the same property values.
- `MixERP.Net.WebControls.StockTransactionFactory` must read the merge hand-off with `SessionHelper.GetSessionKey<MergeModel>("Product")` (the getter-only `View` / `TransactionIdCollection` collections round-trip through Newtonsoft.Json).

## Parity categories

- Routes/endpoints: no `@page` (the component is embedded); new endpoint `GET /_mixerp/stock-transaction-view/merge/{token}` (`MapStockTransactionViewEndpoints`).
- Background jobs / startup tasks / cache invalidation: none in the original; none added (the hand-off store purges on add, no timer).
- Authentication/authorization: none in the control (see host contract).
- Localization: every Titles/Labels/Warnings key is still read through `MixERP.Net.i18n.Resources` at render or handler time.
