# MixERP.Net.WebControls.ScrudFactory — migration notes

.NET Framework 4.5.1 WebForms server-control library → `net10.0` Razor class library (Blazor Server).

- SDK: `Microsoft.NET.Sdk.Razor` + `<FrameworkReference Include="Microsoft.AspNetCore.App" />`.
- Packages: Serilog 1.5.7 → 4.4.1 (`Serilog.FullNetFx` dropped; no sink is configured here).
- Removed references: `System.Web`, `System.Web.Extensions`, `System.Drawing` (no `System.Drawing` type was used).
- Removed files: `packages.config`, `app.config` (only a Serilog binding redirect), `Properties/AssemblyInfo.cs`
  (attributes moved to the csproj: version 1.2.0.1, informational "1.2.0.1 RC", company, product, title,
  copyright, neutral language `en`, `CLSCompliant(true)`, `ComVisible(false)`, Guid `cc5a8002-…`).
- ProjectReference path case fixed (`MixERP.net.Common` → `MixERP.Net.Common`).

## API mapping (old → new)

| Old (WebForms) | New (Blazor) |
|---|---|
| `public class ScrudForm : CompositeControl` | `public partial class ScrudForm : ComponentBase, IDisposable` (`ScrudForm.razor` + `ScrudForm/*.cs`), **not sealed**, public parameterless ctor |
| `public sealed class ScrudItemSelector : CompositeControl` | `public sealed partial class ScrudItemSelector : ComponentBase, IDisposable` (`ScrudItemSelector.razor` + `ScrudItemSelector/*.cs`) |
| public properties (55 on ScrudForm, 16 on ScrudItemSelector) | `[Parameter]` with the same name and type (`Unit` = `MixERP.Net.Common.Models.Unit`), plus `[Parameter] string ID` |
| `public event EventHandler SaveButtonClick / UseButtonClick` | `[Parameter] EventCallback<EventArgs> SaveButtonClick / UseButtonClick` — when set, replaces the built-in save (as before) |
| `new Scrud { KeyColumn = …, … }; ScrudPlaceholder.Controls.Add(scrud);` | `<Scrud KeyColumn="…" TableSchema="…" Table="…" ViewSchema="…" View="…" Text="@Titles.X" DisplayFields="@df" DisplayViews="@dv" … />` |
| `class Scrud : ScrudForm` setting `UserId/UserName/OfficeCode/OfficeId/Catalog` in the ctor | unchanged; ctor-assigned values survive because the parent does not pass those parameters |
| `General/ItemSelector.aspx` → `ScrudSelector.ID = …; ScrudSelector.X = …` | `<ScrudItemSelector ID="ScrudSelector" Catalog="…" ResourceClassName="…" … />` |
| ScrudItemSelector public fields `container`, `filterInputText`, `filterSelect`, `goButton` (Panel/TextBox/DropDownList/Button), `searchGridView` (GridView) | `ElementReference container/filterInputText/filterSelect/goButton`; `MixERPGridView searchGridView` (`@ref`) |
| `Page.Title = Text` | `<PageTitle>` (host needs `<HeadOutlet>`) |
| `Page.ClientScript.RegisterStartupScript`, `WebResource.axd` | `ClientPageRegistry` (+ `FlushAsync(IJSRuntime)`), `/_mixerp/scripts/{assembly}/{resource}` |
| `Response.Redirect(ReturnUrl)` | `NavigationManager.NavigateTo(url, forceLoad: true)` — local URLs only |
| `Request.QueryString[...]` | `NavigationManager.Uri` parsed case-insensitively (keys `page`, `show`, `modal`, `ReturnUrl`, `Schema`, `View`) |
| `HtmlTable` field rows / validators | `Controls/ScrudFormModels.cs` models rendered by `Controls/ScrudFieldTable.razor` |
| `FileUpload.SaveAs` | `InputFile` + `IBrowserFile`, `ScrudFileUpload.UploadFileAsync` (4 MB limit = old default `maxRequestLength`) |

Field model types and `ScrudFieldTable` are public only because Razor components are always public; they are
marked `[EditorBrowsable(Never)]` and are implementation details of ScrudForm.

## Design decisions

1. Partial-class decomposition, file names and namespaces kept (`.Controls`, `.Controls.ListControls`, `.Controls.TextBoxes`, `.Helpers`).
2. `ScrudForm` not sealed (FrontEnd `Scrud` subclass); 1:1 `[Parameter]` mapping; non-CLS members `[CLSCompliant(false)]`.
3. Injected services: `ClientPageRegistry Registry`, `IJSRuntime JS`, `NavigationManager Navigation`. No `HttpContext` in components.
4. UpdatePanel → `<div id="ScrudUpdatePanel" @key="updatePanelVersion">`; the version increments after each server
   event (Save, Use, Cancel, Edit×2, Delete×2) and `OnAfterRenderAsync` calls `scrudInitialize()` (replaces the ASP.NET AJAX
   end-request hook). Because the FrontEnd ran with `enableViewState="false"`, each server event replays the postback:
   live values are read from the page, the message (id/class/text/style) and the panel styles reset to defaults, the
   form is rebuilt and the posted values (incl. selected files) re-applied. The selected grid radio is carried over.
5. Postback buttons → `<input type="submit">` with `@onclick` + `preventDefault`. The client checks that used
   `return(...)` (`scrudConfirmAction` for Edit/Delete, `scrudClientValidation` for Save, `scrudDispalyLoading` for Use,
   Cancel hide/show) run through JS interop before the server action; the original strings are kept as constants. The
   visible toolbar `<button type="button">`s keep their inline onclick strings.
6. Form values are read from the DOM at submit (`scrudReadValues(ids)`) and applied with WebForms post-back rules
   (`ScrudFieldControl.ApplyPostedValue`) because jQuery plugins change inputs without Blazor events.
7. Validators are C# models (Required, Compare Date/Currency/Integer, Regex) with WebForms semantics (empty input passes
   compare/regex; regex must match whole value; Currency ≤ `CurrencyDecimalDigits` decimals; strict domains use
   `GreaterThan 0`). Rendered as `<span id class style="display:none;">` while valid. `Page.Validate()` → `ScrudFormRow.ValidateRows`,
   focusing the first invalid SetFocusOnError control.
8. Scripts stay **embedded resources** (sibling convention: ReportEngine, PartyControl, AttachmentFactory) instead of
   wwwroot static web assets: `Scrud.js` must be read as a string because it is inlined after the per-instance `var`
   block; `ScrudItemSelector.js` is served at
   `GET /_mixerp/scripts/MixERP.Net.WebControls.ScrudFactory/MixERP.Net.WebControls.ScrudFactory.ScrudItemSelector.js`.
   Its old `PerformSubstitution=true` had no tokens to substitute.
9. The ScrudForm grid is rendered from the `MixERPGrid` engine inside `ScrudForm.razor` (select column `width:20px;`);
   the item selector uses `<MixERPGridView>`. Grid radios get `id`/`name` `SelectRadio_{rowIndex}`.
10. Security hardenings: `sisUpdateValue('…')` argument JS-encoded; `ReturnUrl` followed only when local (non-local is
    ignored, logged with Serilog, and the success message is shown); exception messages rendered HTML-encoded.
11. `Properties/AssemblyInfo.cs` deleted; attributes in the csproj.

Other behaviour notes:
- Client vetoes: `scrudConfirmAction` / `scrudClientValidation` results are honoured like the old inline
  `return(...)`: only an explicit `false` cancels; `undefined` (e.g. a `scrudCustomValidator` without `return`, as on
  the BackOffice Flags screen) lets the action proceed.
- After every update-panel refresh (and on first render when Scrud.js was already loaded) the component calls the
  host's `pageLoad()` or, when absent, `initializeItemSelector()` — what ASP.NET AJAX did after each partial postback —
  so the refreshed item-selector anchors are rewired to open the modal.
- `ItemSelectorPath` (DB default `~/General/ItemSelector.aspx`) is resolved to an app-root path before it is written
  into the anchor `href` (the HtmlAnchor resolved `~/` when rendering).
- Unhandled exceptions in server events (non-`MixERPException`, e.g. `Errors.InvalidUserId` or a DB failure) are logged and
  shown in the message label (`id="ScrudError"`) instead of terminating the Blazor circuit (the ASP.NET AJAX partial
  postback showed such errors on the client and kept the page usable).
- Form reset (`$('#form1').each(function(){this.reset();})`) runs through interop before the re-render (after it would
  blank Blazor-filled inputs); it falls back to registering `ScrudFormReset` only when interop is unavailable.
- When `Scrud.js` was already delivered earlier in the circuit, the instance's `var` block (`ScrudJavascriptHelper.GetVariables`)
  is evaluated and `scrudInitialize()` called after the first render.
- The form rebuilds only when Catalog, TableSchema, Table, ViewSchema, View, KeyColumn or Exclude change; Text/Description
  only refresh the title. Pager / show-all navigation within the same component rebinds grid and pager.
- The `generator` meta tag is added once per circuit.
- `AddScriptManager()` is kept as a documented list of the six async triggers (no ScriptManager exists in Blazor).
- Bug fix: the original dereferenced the item-selector anchor without a null check in `ScrudDropDownList.AddDropDownList`,
  throwing `NullReferenceException` for a disabled FK dropdown without DisplayViews (e.g. an `ExcludeEdit` column in edit
  mode). A null guard was added; every case that worked before is unchanged.
- ScrudItemSelector: the grid style is `white-space: nowrap;border-collapse:collapse;` (WebForms merged both); the grid
  renders only once bound (an unbound GridView rendered nothing); empty CSS classes are not emitted; with an empty column
  list Go passes a null filter instead of crashing on `SelectedItem.Value`.
- Known growth: the date picker registers a script under a random key per form load; the registry keeps entries for the
  circuit lifetime (bounded by the number of events in the circuit).

## Intended behaviour changes

- Error messages in the message label are HTML-encoded (the Label rendered `ex.Message` as raw HTML).
- A non-local `ReturnUrl` is ignored after an insert (logged; the success message is shown) — open-redirect hardening.
- `sisUpdateValue('…')` argument is JavaScript-encoded.
- Assembly metadata: empty `AssemblyDescription/Trademark/Culture` attributes are no longer emitted; configuration attribute is not generated (as the original empty value).

## Kept quirks (verbatim, do not "fix")

- `GetVar("cancelButtonId ", …)` — trailing space in the variable name.
- `LastValueHidden` style `display:none;;`; message styles `font-size:16px;;` and `padding:8px 0;;`.
- `GetFailureCssClass` reads the DB key `FailiureCssClass` (typo).
- ScrudItemSelector `GridPanelWidth` sets the **height**; `padding="4px"` rendered as a bogus attribute.
- `TopPanelTableCssClass` / `GridViewPagerCssClass` accepted but without effect (as before).
- `UploadFile(Async)` returns a bare GUID when no file was posted.
- `Helper.AddListItems` compares the selected value case-sensitively.
- Date field shows `ToString("f")` for non-midnight values, `"d"` otherwise.
- Pager icon anchors without href when the page is 0, except the two hard-coded
  `modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden` branches.
- `Save(bool closeForm)` ignores `closeForm`.
- `AjaxProgressTemplate` is unused (now a `RenderFragment` producer).

## Script changes (Scrud.js)

- (a) The ASP.NET AJAX `endRequest` hook was replaced by a comment; ScrudForm calls `scrudInitialize()` through interop.
- (b) `scrudClientValidation()` no longer calls the WebForms client-validation gate (server-side validator models run first).
  It still shows the loading indicator, calls `scrudCustomValidator()` when defined and `scrudRemoveLoading()` on failure.
- (c) New `scrudReadValues(ids)` → `{id: value}` (radio-list table → checked value or ""; file input → file name;
  select/input/textarea → `.value`; missing → "").
- (d) New `scrudClearSelectedRadio()`.
- Everything else (shortcuts ESC/RETURN/CTRL+SHIFT+C/S/A/E/D/P, floating header, `#form1` reset) unchanged.
  `ScrudItemSelector.js` unchanged.

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>();`
- Consumer pages need `@rendermode InteractiveServer` (all postback handlers need a circuit).
- Layout renders `Registry.RenderHead()` / `Registry.RenderScripts()` and `<HeadOutlet>` (for `<PageTitle>`).
- `app.MapCommonEmbeddedScripts();` (serves `ScrudItemSelector.js`).
- `CommonConfiguration.Configure(...)` (MapPath content root, ResolveUrl), `I18nConfiguration.Configure(...)`,
  `PetaPocoConfiguration.Configure(...)`.
- Global scripts: jQuery, jQuery UI datepicker, shortcut.js, `printGridView`, `updateQueryString`, `parseFloat2`,
  Resources.js (`Resources.Questions.AreYouSure()`, `Resources.Titles.NothingSelected()`), colorbox + parent
  `closeItemSelector`, the `.color` picker.
- A host `<form id="form1">` for the reset behaviour; a writable `TempMediaPath` (config.scrud_factory).
- The item-selector anchor's `href` must not be followed by Blazor navigation: the host's colorbox script must
  `preventDefault` on `[role=item-selector]` clicks (as it did in WebForms).

## Consumers (adapted in their own migration steps)

- `FrontEnd/MixERP.Net.FrontEnd/Controls/Scrud.cs` (`sealed class Scrud : ScrudForm`).
- 73 module user controls using `new Scrud()`: BackOffice 36, CRM/Setup 3, Finance/Setup 9, Inventory/Setup 16, Sales/Setup 9.
- `FrontEnd/General/ItemSelector.aspx(.cs)` (ScrudItemSelector).
- Referencing projects: FrontEnd, Sales, Finance, CRM, POS, Inventory, BackOffice modules.

## Parity accounting

- **Routes/endpoints:** no `@page` (both are embedded components). `ScrudItemSelector.js` endpoint above; both manifest
  names verified in the built dll. Generated URLs unchanged: pager `?page=N` (+ modal variants), `?show=all|compact&Page=1`,
  `{ItemSelectorPath}?Schema&View&AssociatedControlId&ResourceClassName`, `customFormUrl?{keyColumn}={id}`, `ReturnUrl`.
  The 8 postback events are component handlers: Save, Use, Cancel, Edit top/bottom, Delete top/bottom, Go.
- **Background jobs / startup tasks:** none. **Cache:** none (`DbConfig.GetScrudParameter` is an uncached DB read, as before).
  Startup-script keys: `ScrudFormScript`, `ScrudFormReset`, `ScrudItemSelector`, `datePicker_*`.
- **Authorization:** `DenyAdd`/`DenyEdit`/`DenyDelete` ⇒ `MixERPException(Titles.AccessIsDenied)` shown with `id="ScrudError"`;
  `UserId <= 0` ⇒ `InvalidOperationException(Errors.InvalidUserId)`; `ExcludeEdit` columns disabled in edit mode and
  excluded from the update. `[AspNetHostingPermission]` (CAS) removed — CAS does not exist on .NET. The components
  inherit the host page's authorization.
- **Localization:** all `Titles.*`, `Errors.InvalidUserId`, `Errors.KeyValueMismatch`, and `ResourceManager.GetString(ResourceClassName, …)`
  lookups are evaluated at parameter/render time; CurrentCulture formatting kept for dates, `PageN` and validators.
