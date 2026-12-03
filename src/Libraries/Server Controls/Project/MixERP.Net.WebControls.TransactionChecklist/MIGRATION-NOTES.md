# MixERP.Net.WebControls.TransactionChecklist — migration notes

.NET Framework 4.5.1 WebForms server control → **net10.0-windows** Razor class library (Blazor component).
`EnableWindowsTargeting=true`; the Windows target is required because the project references
`MixERP.Net.HtmlParser` (WinForms + HtmlRenderer.WinForms), which renders the e-mailed report to an image.
`[assembly: SupportedOSPlatform("windows")]` is declared in `Properties/AssemblyInfo.cs` (GenerateAssemblyInfo=false
suppresses the SDK-generated one).

## Old → new API

| WebForms (before) | Blazor (after) |
|---|---|
| `TransactionChecklistForm : CompositeControl` added through `Placeholder.Controls.Add(checklist)` | `<TransactionChecklistForm Text="..." ReportPath="~/..." ... />` (or the FrontEnd subclass as `<Checklist ... />`) |
| 28 public auto-properties | 28 `[Parameter]` properties, same names and types |
| `new Unit Width` (only `.Value` was read, rendered as px) | `double Width` (pixels; `<= 0` → 400px default) |
| `LinkButton EmailReportLinkButton` postback | `<a id="EmailReportLinkButton" @onclick="EmailLinkButton_Click">` |
| `Button OKButton` postback (`CausesValidation=true`) | `<input type="button" id="OKButton" @onclick="OkButton_Click">`; the handler evaluates the required-reason rule first. `type="button"` so an enclosing form is never posted. |
| `RequiredFieldValidator ReasonTextBoxRequired` (Display=Dynamic) | `<span id="ReasonTextBoxRequired" class="error-message">` rendered only while the reason is empty/whitespace; re-validated on change |
| `TextBox ReasonTextBox` (MultiLine, Rows=5) | `<textarea id="ReasonTextBox" rows="5" @bind="reasonText">` |
| `HiddenField EmailHidden` (filled by jQuery, read on postback) | plain `<input type="hidden" id="EmailHidden">` (not Blazor-bound); read in the e-mail handler as a JS stream (`IJSStreamReference`, up to 4 MB, the former postback limit) because the report HTML exceeds the 32 KB SignalR message limit |
| `Literal`/`Label` fields (title, subtitle, verification, message) | string fields rendered through `MarkupString` (Literal/Label text was not encoded) |
| `Page.Request["TranId"]` | `TranId` from `NavigationManager.Uri` query (`QueryHelpers.ParseQuery`, case-insensitive), `Conversion.TryCastLong`, invariant string ("0" when missing) |
| `Control.ResolveUrl` / `HtmlAnchor.HRef` "~/" resolution | resolved against `NavigationManager.BaseUri` (works without an HttpContext during interactive rendering); other URLs go through `PageUtility.ResolveUrl` |
| `PageUtility.GetCurrentPageUrl(this.Page)` | `PageUtility.GetCurrentPageUrl(NavigationManager)` |
| `JSUtility.AddJSReference(this.Page, ...)` | `JSUtility.AddJSReference(ClientPageRegistry, ...)`, same resource name and key `"TransactionChecklistForm"` |
| `CreateChildControls` | `OnParametersSet` (AddHeader → AddButtons → AddWidthdrawDiv → AddEmailHidden → AddScript); markup in `TransactionChecklistForm.razor` in the original order |
| `RecreateChildControls` / `EnsureChildControls` | normal Blazor re-rendering (no equivalent needed) |
| ViewState persistence of the subtitle / message between postbacks | component fields; the initial subtitle (`TransactionPostedSuccessfully`) and empty message are set once in `OnInitialized` |
| `sealed override Dispose()` disposing child controls | `IDisposable.Dispose()` + `protected virtual Dispose(bool)`: unsubscribes `LocationChanged`, clears state fields |

The class stays `public partial` and **not sealed** with a public parameterless constructor, because
`FrontEnd/Controls/CheckList.cs` derives from it and sets `Catalog` in its constructor (values set by a subclass
constructor survive, since Blazor only assigns parameters the parent passes).

Because a Blazor component outlives the WebForms request, the query-string-derived state (TranId, anchor URLs,
verification status) is recomputed on `NavigationManager.LocationChanged`; when the TranId changes, the state a new
page started with (subtitle, message, reason text, validator) is reset.

Client-script failures (`JSException`, interop timeouts) are logged and do not end the circuit — in WebForms a
script error only broke the script, never the server-side page.

## Removed attributes

- `[ToolboxData(...)]` — Visual Studio WebForms designer attribute, no equivalent.
- `[assembly: WebResource(...)]` — replaced by the embedded resource with `LogicalName`
  `MixERP.Net.WebControls.TransactionChecklist.Scripts.TransactionChecklist.js`, served by
  `MixERP.Net.Common`'s `MapCommonEmbeddedScripts()` at
  `/_mixerp/scripts/MixERP.Net.WebControls.TransactionChecklist/MixERP.Net.WebControls.TransactionChecklist.Scripts.TransactionChecklist.js`.
- `[AspNetHostingPermission(...)]` — Code Access Security does not exist on modern .NET.
- `app.config` deleted (only an empty `<assemblyBinding>`).

## Script (Scripts/TransactionChecklist.js)

Behaviour unchanged; the logic is wrapped in `window.initializeTransactionChecklist()` (called once at the end of
the file) and the click bindings are namespaced (`click.tcl`) with `off().on()` so a re-run never double-binds.
The component:
- flushes the registered script through `ClientPageRegistry.FlushAsync(IJSRuntime)` on first render;
- calls `initializeTransactionChecklist()` when the script was already delivered earlier in the circuit;
- calls it again after the e-mail and OK handlers, which formerly were postbacks that reloaded the page (re-hiding
  the withdraw panel and re-preparing the e-mail template).

## Encoding / security note

Resource templates and button texts are rendered raw, exactly as the Literal/Label/InnerHtml output was.
`InnerText` values (`Questions.WithdrawalReason`, `Labels.TransactionWithdrawalInformation`) are rendered encoded.
**Deliberate hardening:** the user-supplied values formatted into the raw templates — `VerifierName`,
`VerificationReason` (typed by users when rejecting/withdrawing) and `PartyEmailAddress` — are HTML-encoded with
`WebUtility.HtmlEncode`. The output is identical for values without HTML characters and the stored-XSS sink through
the verification reason is closed.

## Parity accounting

- **Routes / endpoints:** the project has no route of its own; the component is embedded in host pages. The two
  server round trips (e-mail link, OK/withdraw) became `@onclick` handlers. `showWindow(...)` report URLs and the
  `~/Modules/BackOffice/AttachmentManager.mix` URL are host routes, preserved verbatim.
- **Background jobs / startup / caching:** none. Verification status is queried on each parameter set / location
  change and after a withdrawal, without caching (as before).
- **Authentication / authorization:** none in this control. `RestrictedTransactionMode` and `UserId` are supplied by
  the host and their business guards are ported unchanged; the component inherits the host page's authorization.
- **Localization:** all `Titles`/`Labels`/`Questions` keys are read at render/handler time (current culture applies);
  verification dates still use `CurrentCulture.GetCurrentUICulture()`.
- `Styling.cs` (empty partial) and `Helpers/TransactionChecklistResourceHelper.cs` (empty internal static class) are
  kept as they were. `Helpers/EmailHelper.cs` is unchanged (compiles against the migrated HtmlParser / Messaging.Email
  / Common APIs).

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>()`; the layout renders `Registry.RenderScripts()`; `app.MapCommonEmbeddedScripts()`.
- jQuery + jQuery UI (`.position`) and the global `showWindow` function loaded by the layout.
- **Interactive render mode** (InteractiveServer) on the hosting page/component: the e-mail and withdraw handlers need a circuit.
- A writable `~/Resource/Temp/Images/` (mapped through `PageUtility.MapPath`) for the e-mail images, and
  `TransactionChecklistConfigFileLocation` in configuration (`ConfigurationHelper.GetTransactionChecklistParameter`).
- The **Windows Desktop runtime** at run time (net10.0-windows dependency closure through HtmlParser).
- Static ids the script and pages rely on: `AttachmentAnchor`, `CustomerReportAnchor`, `EmailReportLinkButton`,
  `AddNewAnchor`, `PrintGLAnchor`, `PrintReceiptAnchor`, `ViewAnchor`, `ViewReportAnchor`, `WithdrawAnchor`,
  `WithdrawDiv`, `ReasonTextBox`, `ReasonTextBoxRequired`, `OKButton`, `CancelButton`, `EmailHidden`.

## Consumers to adapt (in their own migration steps)

- `FrontEnd/MixERP.Net.FrontEnd/Controls/CheckList.cs` (`Checklist : TransactionChecklistForm`).
- The ~30 module confirmation `.ascx.cs` files (Sales, Purchase, Inventory, Finance) that set properties imperatively
  and add the control to a placeholder → render `<Checklist ... />` with parameters.
- `Modules/FirstSteps.aspx` / `Application/FirstSteps.cs`.
