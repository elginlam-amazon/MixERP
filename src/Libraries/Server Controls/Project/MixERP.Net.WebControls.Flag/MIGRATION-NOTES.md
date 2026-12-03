# MixERP.Net.WebControls.Flag — migration notes

.NET Framework 4.5.1 WebForms server control → net10.0 Razor class library (`Microsoft.NET.Sdk.Razor`), Blazor Server target.

## Old → new API

| WebForms (before) | Blazor (after) |
|---|---|
| `public sealed partial class FlagControl : CompositeControl` | `public sealed partial class FlagControl : ComponentBase, IDisposable` (`FlagControl.razor` + `FlagControl/*.cs`) |
| `new FlagControl { ID = "FlagPopUnder", AssociatedControlId = "FlagButton", CssClass = "...", OnClientClick = "return getSelectedItems();", Catalog = catalog }` | `<FlagControl ID="FlagPopUnder" AssociatedControlId="FlagButton" CssClass="ui form segment initially hidden" OnClientClick="return getSelectedItems();" Catalog="@catalog" Updated="Flag_Updated" />` |
| `public event FlagUpdated Updated` / `delegate void FlagUpdated(object sender, FlagUpdatedEventArgs e)` | `[Parameter] EventCallback<FlagUpdatedEventArgs> Updated` |
| Consumer handler `void Flag_Updated(object sender, FlagUpdatedEventArgs e)` | `void Flag_Updated(FlagUpdatedEventArgs e)` (or `Task`); no consumer read `sender` |
| `FlagUpdatedEventArgs(int flagId)` / `FlagId` | unchanged |
| `asp:Button` (submit, `onclick="{OnClientClick}"`, server `Click`) | `<input type="button" @onclick>`; `OnClientClick` is evaluated first through `IJSRuntime` as a function body; a `false` result cancels `Updated` exactly as `return false` cancelled the postback. `type="button"` so no enclosing form is posted. |
| `DropDownList` (DataTextField=FlagTypeName, DataValueField=FlagTypeId) | `<select @bind>` with options from `FlagType.GetFlagTypes(Catalog)`; initial selection = first item (DropDownList `SelectedValue` semantics); empty list → `FlagId` 0 |
| `HtmlInputButton` Close (`$('#{ID}').toggle(500);`) | identical client-only `onclick` attribute |
| `CreateChildControls` (container → Initialize → AddScript) | `OnParametersSet` (BindFlagTypeDropDownList → AddScript) + markup in `FlagControl.razor` |
| `RecreateChildControls` / `EnsureChildControls` / `Render(HtmlTextWriter)` | normal Blazor rendering (re-render on parameter/state change) |
| `PageUtility.RegisterJavascript("flag", script, this.Page, true)` | `PageUtility.RegisterJavascript("flag", script, ClientPageRegistry, true)`; same key and identical script text |
| `Dispose()` override disposing child controls | `IDisposable.Dispose()` clearing the flag type list and selected value (idempotent guard kept) |

## Removed attributes

- `[ToolboxData("<{0}:Flag runat=server />")]` — Visual Studio WebForms designer attribute, no Blazor equivalent.
- `[AspNetHostingPermission(SecurityAction.Demand, Level = AspNetHostingPermissionLevel.Minimal)]` — Code Access Security is not supported on .NET Core; this was not an authorization rule.

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>()`; the layout renders `Registry.RenderScripts()` (static SSR). In interactive mode the component calls `FlushAsync` in `OnAfterRenderAsync`.
- When the component is mounted again in the same circuit (key `"flag"` already delivered), it re-runs the same binding script once so the new `#{AssociatedControlId}` button is bound.
- jQuery + jQuery UI (`.position`), the global `popUnder(div, button)` from `Scripts/mixerp/core/dom/popunder.js`, and the i18n `Resources.js` (used by `getSelectedItems()` → `Resources.Titles.NothingSelected()`).
- The host component must use an INTERACTIVE render mode (`InteractiveServer`); the Update button needs a circuit.

## Static-id contract

`clientIDMode="Static"` ids are literal and preserved: root `<div id="{ID}">` (normally `FlagPopUnder`), `<select id="{ID}DropDownList">` (normally `FlagPopUnderDropDownList`), and the associated button `#{AssociatedControlId}`. The original `Panel` container `<div>` (no id) still wraps the panel.

## Consumers to adapt (separate migration steps)

- `Libraries/Server Controls/Project/MixERP.Net.WebControls.TransactionViewFactory/Control/Flag.cs`
- `Libraries/Server Controls/Project/MixERP.Net.WebControls.StockTransactionView/Control/Flag.cs`
- `FrontEnd/.../Modules/Inventory/TransferRequest.ascx.cs`
- `FrontEnd/.../Modules/Finance/Reports/AccountStatement.ascx.cs`
- `FrontEnd/.../Modules/Inventory/Reports/AccountStatement.ascx.cs`

## Parity accounting

- Routes/endpoints: none. The only server round trip (Update click) is now `@onclick` → `Updated` EventCallback. No `@page`.
- Background jobs / startup tasks / caching: none; flag types are queried on load (reloaded when `Catalog` changes), no caching, as before.
- Authentication/authorization: none in this control; it inherits the host page's authorization.
- Localization: `Titles.FlagThisTransaction`, `Labels.FlagLabel`, `Labels.SelectAFlag`, `Titles.Update`, `Titles.Close` are read at render time (current culture applies). Text is HTML-encoded as with `InnerText`.
- `app.config` (empty `<assemblyBinding>`) deleted; binding redirects do not apply on .NET Core.
