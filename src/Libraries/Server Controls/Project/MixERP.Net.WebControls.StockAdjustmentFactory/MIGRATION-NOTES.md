# MixERP.Net.WebControls.StockAdjustmentFactory — migration notes

This project moved from a .NET Framework 4.5.1 WebForms server control to a net10.0 Razor class library (`Microsoft.NET.Sdk.Razor`). The target family is Blazor Server.

## Old → new API

| Before (WebForms) | After (Blazor / ASP.NET Core) |
|---|---|
| `public partial class FormView : CompositeControl` | The `FormView` Razor component: `FormView.razor` plus the partial classes in `FormView/*.cs`. Use it as `<FormView Text=".." StoreServiceUrl=".." ... />`. |
| 13 public properties: `ItemIdQuerySericeUrl`, `ItemPopupUrl`, `ItemServiceUrl`, `StoreServiceUrl`, `ShippingCompanyServiceUrl`, `Text`, `UnitServiceUrl`, `ValidateSides`, `HideSides`, `Catalog`, `OfficeId`, `DisplayShipper`, `DisplaySourceStore` | `[Parameter]`s with the same names and types. The misspelled `ItemIdQuerySericeUrl` is unchanged. |
| `CreateChildControls()` / `RecreateChildControls()` / `Render(HtmlTextWriter)` | `FormView.razor` renders the same sections, in the same order, inside the root `<span>`. The original container was an `HtmlGenericControl`, whose default tag is `span`. |
| `private HtmlGenericControl container` | `private ElementReference container`, bound with `@ref` on the root `<span>`. |
| `private DateTextBox dateTextBox` (WebForms control) | `private DateTextBox dateTextBox`, bound with `@ref` on the `<DateTextBox>` Razor component from WebControls.Common. It receives the same `ID="ValueDateTextBox"`, `Mode=FrequencyType.Today`, `Catalog` and `OfficeId`. |
| `Dispose()` / `Dispose(bool)` | `IDisposable` with the same idempotent `disposed` guard. It clears `container` and `dateTextBox`; the renderer owns the child component's lifetime. |
| `FormHelper.GetFields()` / `GetField()` returning pre-classed `HtmlGenericControl` divs | Same internal names. They now return the CSS classes (`"inline fields"`, `"small field"`) used by the divs in `FormView.razor`. |
| `GetHeaderCell(...)` / `GetHeaderRow()` returning `TableHeaderCell` / `TableHeaderRow` | Same names and arguments (`FormView/GridPanel.cs`). They now return `RenderFragment`s. |
| `JSUtility.AddJSReference(this.Page, ...)`, `PageUtility.RegisterJavascript(..., this.Page, true)` | The same calls with the injected `ClientPageRegistry`, made in `OnInitialized`. For interactive rendering, `OnAfterRenderAsync(firstRender)` runs `ClientPageRegistry.FlushAsync(IJSRuntime)` and then `RunScriptsForThisInstanceAsync()` (see "Script execution in Blazor Server"). |
| `[assembly: WebResource("MixERP.Net.WebControls.StockAdjustmentFactory.FormView.js", ...)]` + WebResource.axd | `<EmbeddedResource LogicalName="MixERP.Net.WebControls.StockAdjustmentFactory.FormView.js">`, served by `MapCommonEmbeddedScripts()` at `GET /_mixerp/scripts/MixERP.Net.WebControls.StockAdjustmentFactory/MixERP.Net.WebControls.StockAdjustmentFactory.FormView.js`. |

### Where each original builder method went

| Original file and method | Now |
|---|---|
| `Header.cs`: `CreateHeader`, `AddRuler` | `FormView.razor`: `<h2>@Text</h2>` (encoded, as `InnerText` was) and `<div class="ui divider">` |
| `TopPanel.cs`: `CreateTopPanel`, `AddDateTextBox`, `AddReferenceNumberTextBox` | `FormView.razor` top panel section |
| `GridPanel.cs`: `CreateGridPanel` | `FormView.razor` grid section. `GetHeaderCell` and `GetHeaderRow` stay in `GridPanel.cs`. |
| `GridInlineForm.cs`: `GetControlRow`, `GetCell`, and the `Add*` methods | `FormView.razor` `<tr class="footer-row ui form">` section, one `<td>` per original `Add*` method |
| `BottomPanel.cs`: `AddErrorLabelBottom`, `CreateBottomPanel`, `AddSourceStoreSelect`, `AddShippingCompanySelect`, `AddStatementReferenceTextArea`, `AddSaveButton` | `FormView.razor` bottom section. `BottomPanelCssClass` stays in `BottomPanel.cs`. |
| `JavaScript.cs`: `AddInlineScript`, `AddJavascript` | Unchanged names in `FormView/JavaScript.cs` |

Each section in `FormView.razor` carries a comment naming the original method.

## Removed or retired items

- `[ToolboxData]`: a WebForms designer attribute with no Blazor equivalent.
- `[AspNetHostingPermission(SecurityAction.Demand, Level = Minimal)]`: Code Access Security does not exist on .NET (Core). It was not an authorization rule, and the component inherits the host page's authorization.
- `[assembly: WebResource]`: replaced by the embedded-resource endpoint described above.
- `System.Web` and `System.Drawing` references. `System.Drawing` was unused.
- `app.config`: it held only an empty `<assemblyBinding>`, and binding redirects do not exist on .NET (Core).

## Behaviour contracts

### Static ids
The host used `clientIDMode="Static"`, so these ids are literal. `FormView.js` and the Inventory controls select by them:

- ValueDateTextBox (rendered by DateTextBox), ReferenceNumberInputText, TransferGridView, TransactionTypeSelect, StoreSelect
- ItemCodeInputText, ItemSelect, UnitSelect, QuantityInputText, AddButton, ErrorLabel
- SourceStoreSelect, ShippingCompanySelect, StatementReferenceTextArea, SaveButton

### Table shape
`#TransferGridView` starts with exactly 2 `<tr>`: the header row in `<thead>` and the control row in `<tbody>`. `FormView.js` treats `find("tr").length === 2` as "grid empty" and inserts new rows before `tr:last`.

### Script order
The variables script (key `StockAdjustmentFormViewInlineScript`) is registered before `FormView.js` (key `FormView`).

### Conditional elements
`SourceStoreSelect` and `ShippingCompanySelect` are rendered only when `DisplaySourceStore` and `DisplayShipper` are set. `FormView.js` checks `.length`. `TransactionTypeSelect` and the Type header are omitted when `HideSides` is set.

### No re-render
`FormView.js` mutates the DOM by inserting rows, so consumers should pass stable parameter values. The component has no mutable state of its own and does not re-render itself.

### Script execution in Blazor Server
In WebForms, every page load ran both scripts fresh. A Blazor Server circuit keeps one scoped `ClientPageRegistry` for its whole lifetime. That registry ignores a second registration of a key, and `FlushAsync` runs each key only once.

- **First `FormView` in a circuit:** its scripts are delivered through `FlushAsync` in `OnAfterRenderAsync(firstRender)`.
- **Later `FormView`s:** for example, navigating from Transfer to TransferRequest. `OnInitialized` records that the keys are already registered (`inlineScriptRegisteredEarlier` / `javascriptRegisteredEarlier`). `RunScriptsForThisInstanceAsync()` then injects this instance's variables, with its own parameter values such as `validateSides`, followed by `FormView.js`, in the same order. They bind to the markup the instance has just rendered.
- **Prerendering:** the interactive render replaces the prerendered DOM, so `FormView.js` runs again and binds the new elements. Its element handlers attach to the fresh elements. The two document-level `shortcut.add` bindings (F4 and CTRL+ENTER) are preceded by `shortcut.remove`, so they are re-bound rather than stacked. This is the only change made to `FormView.js`.
- **Shared follow-up:** `DateTextBox` (WebControls.Common) and the other migrated controls register their scripts through the same circuit-scoped key de-duplication. The same "second instance in a circuit" consideration applies to them. That belongs to the WebControls.Common / host integration step.

### Original quirks kept as-is
- `validateSides` is emitted as the JS string `'true'` / `'false'`. `GetVar` uses its default `isString=true`.
- The bottom panel's class is just `ui form`, because the original replaced `inline fields`.
- The "Action" header text is raw, not HTML-encoded (`TableHeaderCell.Text` semantics).
- The root container is a `<span>`.
- `FormView.js` line 2 selects `#DateTextBox`, which matches no element; this was already true in the original.

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>()`, because the component injects it, as well as `IJSRuntime`.
- `app.MapCommonEmbeddedScripts()`, which serves `FormView.js`.
- For static rendering, the scripts must be written by an outlet component placed after `@Body` that re-renders on `ClientPageRegistry.Changed`. A plain `RenderScripts()` call in the layout markup is not enough: it runs before the `@Body` components register their scripts, so on the first pass it finds nothing. The integration step must confirm that `FormView.js` reaches the static output.
- `MixERP.Net.i18n.I18nConfiguration.Configure(...)` at startup. Server-side `Titles.*` keys resolve at render time in the current culture:
  - ValueDate, RefererenceNumberAbbreviated, Type, Store, ItemCode, ItemName, Unit, Quantity, Action
  - Add, Save, StatementReference, DeliverFrom, ShippingCompany
- `DateTextBox` needs `CommonConfiguration.Configure(...)` and the application dates (`MixERP.Net.ApplicationState.Dates`), as in the original.
- The i18n `Resources.js` endpoint. The script calls `Resources.Titles.Select()`, `Resources.Warnings.DuplicateEntry()`, `Resources.Warnings.GridViewEmpty()` and `Resources.Errors.ReferencingSidesNotEqual()`.
- Host-global JavaScript used by `FormView.js`:
  - jQuery
  - `shortcut` (F4 item popup, CTRL+ENTER)
  - `ajaxDataBind`, `appendParameter`, `getData`, `tableToJSON`
  - `addLoader` / `removeLoader`, `ajaxUpdateVal`, `showWindow`, `isNullOrWhiteSpace`
  - `$.notify`, `removeRow` / `toggleDanger` / `toggleSuccess`

## Consumer adaptation (Inventory module)

`Modules/Inventory/Entry/Transfer.ascx.cs`, `TransferDelivery.ascx.cs` and `TransferRequest.ascx.cs` currently do this:

```csharp
using (FormView form = new FormView()) { form.X = ...; Placeholder1.Controls.Add(form); }
```

When those controls are migrated, replace that with `<FormView X="..." ... />`, using the same parameter values.

The consumers must also keep providing:
- `<input type="hidden" id="ItemIdHidden" />`
- the global `StockAdjustmentFactory_FormvView_SaveButton_Callback()` function

Routes: the component has no `@page`, and its only URL is the embedded script. The consumers pass in the `ItemData.asmx` URLs (GetStores, GetItems, GetUnits, GetItemCodeByItemId, GetShippers) and `ItemsPopup.mix`. When the Inventory step ports the ASMX service, it must either:
- keep those URLs and the `{ "d": ... }` response envelope that `ajaxDataBind` reads, or
- update the parameter values it passes.

## Background jobs, startup tasks, caching, authorization

There are none in this project.
