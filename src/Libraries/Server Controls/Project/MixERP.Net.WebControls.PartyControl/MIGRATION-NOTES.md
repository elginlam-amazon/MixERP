# MixERP.Net.WebControls.PartyControl — migration notes

.NET Framework 4.5.1 WebForms server control → net10.0 Razor class library (`Microsoft.NET.Sdk.Razor`),
Blazor Server target family.

## Old → new API

| Before (WebForms) | After (Blazor / ASP.NET Core) |
|---|---|
| `public sealed partial class PartyControl : CompositeControl` | Razor component `PartyControl` (`PartyControl.razor` + partial `PartyControl.cs`, `Sources/*.cs`). Use as `<PartyControl />`. |
| `CreateChildControls()` / `RecreateChildControls()` / `Render(HtmlTextWriter)` | `PartyControl.razor` renders the root `<div>` and `RenderContents()` builds header → tabs → tab bodies → 3 hidden fields, in the original order. |
| `public Panel container` | `public ElementReference container` (bound with `@ref` on the root `<div>`). |
| `Dispose()` / `Dispose(bool)` | `@implements IDisposable`, same idempotent `disposed` guard; clears `container`. |
| `ControlHelper.GetAnchor/GetButton/GetGenericControl/GetInputText/GetNewRow/GetSelect` returning `HtmlAnchor`/`HtmlButton`/`HtmlGenericControl`/`HtmlInputText`/`HtmlTableRow`/`HtmlSelect` | Same names and parameters, now return `Microsoft.AspNetCore.Mvc.Rendering.TagBuilder`. `GetLabelText` still returns `string`. Render with `(MarkupString)tag.ToMarkupString()` (MixERP.Net.Common `HtmlControlHelper`). |
| `HiddenField` | `<input type="hidden" id="{id}" name="{id}" />` |
| `JSUtility.AddJSReference(this.Page, ...)` | `JSUtility.AddJSReference(ClientPageRegistry, ...)` in `OnInitialized`; `ClientPageRegistry.FlushAsync(IJSRuntime)` in `OnAfterRenderAsync(firstRender)` for interactive rendering. |
| `[assembly: WebResource("MixERP.Net.WebControls.PartyControl.PartyControl.js", ...)]` + WebResource.axd | `<EmbeddedResource LogicalName="MixERP.Net.WebControls.PartyControl.PartyControl.js">`, served at `GET /_mixerp/scripts/MixERP.Net.WebControls.PartyControl/MixERP.Net.WebControls.PartyControl.PartyControl.js` by `MapCommonEmbeddedScripts()`. |

Encoding is unchanged: label, anchor and `<strong>` cell content are raw HTML (as `Literal`/`InnerHtml` were);
the Go button text is HTML-encoded (as `HtmlButton.InnerText` was).

## Removed attributes

- `[ToolboxData]` — WebForms designer attribute; no Blazor equivalent.
- `[AspNetHostingPermission(SecurityAction.Demand, Level = Minimal)]` — Code Access Security does not exist on .NET (Core); everything runs full trust. It was not an authorization rule.
- `[assembly: WebResource]` — replaced by the embedded-resource endpoint above.
- `System.Web` and `System.Drawing` references (the latter was unused).

## Static-id contract

The host used `clientIDMode="Static"`, so these ids are literal and are selected by `PartyControl.js` and the
Sales `Receipt.js` (`#OfficeDueAmountHidden`, `goButtonCallBack`). They must not change:
PartyCodeTextBox, PartyDropDownList, GoButton, home, party-summary, transaction-summary,
addresses-and-contact-info, PartyTypeSpan, EmailAddressSpan, PANNumberSpan, SSTNumberSpan, CSTNumberSpan,
CreditAllowedSpan, MaxCreditPeriodSpan, MaxCreditAmountSpan, GLHeadSpan, DefaultCurrencySpan,
TotalDueAmountSpan, OfficeDueAmountSpan, LastPaymentDateSpan, TransactionValueSpan, AddressDiv,
ShippingAddressesDiv, TotalDueAmountHidden, OfficeDueAmountHidden, AccruedInterestHidden.
CSS classes and `data-tab` attributes are also unchanged (Semantic UI tabs depend on them).

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>()` (injected by the component).
- `app.MapCommonEmbeddedScripts()` (serves PartyControl.js).
- The layout renders `ClientPageRegistry.RenderScripts()` at the end of `<body>` for static rendering. The
  component registers its script in `OnInitialized`, i.e. after the layout started rendering, so the scripts
  outlet must render after the body (e.g. a component placed after `@Body`) or re-render on
  `ClientPageRegistry.Changed`.
- jQuery, Semantic UI and the global MixERP helpers used by the script: `getAjax`, `ajaxDataBind`,
  `appendParameter`, `getData`, `logAjaxErrorMessage`, `isNullOrWhiteSpace`, `parseFloat2`, `convertToDebit`,
  `$.notify`, `$.number`, `currencyDecimalPlaces`/`decimalSeparator`/`thousandSeparator`, `String.format`,
  `getSelectedValue`.
- The i18n `Resources.js` endpoint (the script calls `Resources.Titles.NothingSelected()`, `Resources.Titles.Yes()`,
  `Resources.Titles.No()`, `Resources.Labels.DaysLowerCase()`).
- `MixERP.Net.i18n.I18nConfiguration.Configure(...)` at startup (server-side `Titles.*` resolve per render, using the current culture).

## Service dependency (Inventory module)

`PartyControl.js` calls `/Modules/Inventory/Services/PartyData.asmx/GetParties`, `/GetPartyView`, `/GetPartyDue`
and `/GetShippingAddresses`, and reads the ASMX JSON envelope (`msg.d`). When the Inventory step ports the
`.asmx` service, it must keep these URLs and the `{ "d": ... }` response shape, or update these four literals
in `PartyControl.js`.

## Consumer adaptation

Sales `Modules/Sales/Entry/Receipt.ascx.cs`: `Placeholder1.Controls.Add(new PartyControl())` becomes
`<PartyControl />` in the converted Receipt component (`@using MixERP.Net.WebControls.PartyControl`).

## Parity accounting

- Routes/endpoints: the project exposes no route of its own; the component has no `@page` (it is embedded by
  the Sales Receipt component). Its only URL is the embedded-script URL above.
- Background jobs, startup tasks, cache invalidation: none.
- Authentication/authorization: none; the component inherits the authorization of the host page.
