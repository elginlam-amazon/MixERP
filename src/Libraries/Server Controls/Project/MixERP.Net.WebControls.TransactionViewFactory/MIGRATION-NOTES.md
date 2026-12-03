# MIGRATION-NOTES: MixERP.Net.WebControls.TransactionViewFactory

.NET Framework 4.5.1 WebForms server control (`TransactionView : CompositeControl`) → Blazor Server Razor class
library (`Microsoft.NET.Sdk.Razor`, `net10.0`, `FrameworkReference Microsoft.AspNetCore.App`). Strong-name signing
with `Mix Open Foundation.snk` is kept.

## API: old → new

| WebForms (old) | Blazor (new) |
|---|---|
| `TransactionView view = new TransactionView { Text = ..., DisplayFlagButton = true, ... }; Placeholder.Controls.Add(view);` | `<TransactionView Text="..." DisplayFlagButton="true" Catalog="@catalog" OfficeId="@officeId" UserId="@userId" ... />` rendered with `@rendermode InteractiveServer` |
| 23 public properties | 23 `[Parameter]`s with the same names and types (AddNewPath, Book, Catalog, DateFromFromFrequencyType, DateToFrequencyType, DisplayAddButton, DisplayApproveButton, DisplayFlagButton, DisplayPrintButton, DisplayRejectButton, GridViewCssClass, OfficeName, PostedBy, Reason, ReferenceNumber, StatementReference, Status, Text, TranCode, TranId, VerifiedBy, UserId, OfficeId) |
| `[ToolboxData]` | removed (designer only) |
| `[AspNetHostingPermission(SecurityAction.Demand, ...)]` | removed: .NET has no Code Access Security; this was not an authorization rule |
| `[assembly: WebResource("...TransactionViewFactory.js")]` + `JSUtility.AddJSReference(Page, ...)` | static web asset `wwwroot/TransactionViewFactory.js`, served at `_content/MixERP.Net.WebControls.TransactionViewFactory/TransactionViewFactory.js`, registered with `PageUtility.RegisterJavascript("TransactionView", ..., ClientPageRegistry, false)` |
| `CreateChildControls` (SetDefaultValues, BindGrid, AddJavascript) | `OnInitialized` (AddJavascript) + `OnParametersSet` (initial dates, SetDefaultValues, BindGrid — re-run only when the parameters they depend on change, so user input is not overwritten) |
| `Render(HtmlTextWriter)` / `RecreateChildControls` | Razor rendering |
| `Flag_Updated(object, FlagUpdatedEventArgs)` | `Task Flag_Updated(FlagUpdatedEventArgs)` via `FlagControl.Updated` EventCallback; reads `SelectedValuesHidden` through JS interop first |
| `ShowButton_Click(object, EventArgs)` | `Task ShowButton_Click()` via `@onclick`; reads the datepicker-set date inputs through JS interop first |
| `TransactionGridView_RowDataBound(object, GridViewRowEventArgs)` (empty) | `TransactionGridView_RowDataBound(MixERPGridRowEventArgs)` (empty, still wired) |
| `Dispose()` of 17 child controls | `IDisposable.Dispose()` clears component state and references (idempotent) |

## File → markup / code mapping

| Original file | New location |
|---|---|
| `Control/Control.cs` | `TransactionView.razor` (panel `<span>`, order of CreateChildControls) + `Control/Control.cs` (lifecycle, initial dates, ResolveUrl) |
| `Control/Heading.cs` (`AddHeading`) | `<h1>@Text</h1>` in `TransactionView.razor` (file removed) |
| `Control/Buttons.cs` (`AddButtons`, `AddAddButton`, `AddFlagButton`, `AddApproveButton`, `AddRejectButton`, `AddPrintButton`) | `<div class="ui icon buttons">` in `TransactionView.razor`; `GetAddButtonOnClick()` in `Control/Buttons.cs` |
| `Control/TopPanel.cs` (`AddTopPanel` + 13 `Add*` helpers) | `<div class="ui form segment">` in `TransactionView.razor`; field state + `ReadDatesAsync` in `Control/TopPanel.cs` |
| `Control/GridPanel.cs` (`AddGridPanel`, `AddGridView`, `BindGrid`) | `<MixERPGridView>` in `TransactionView.razor`; `BindGrid` in `Control/GridPanel.cs` |
| `Control/HiddenFields.cs` (`AddHiddenFields`) | `<input type="hidden" id="SelectedValuesHidden">` in `TransactionView.razor`; `ReadSelectedValuesAsync` in `Control/HiddenFields.cs` |
| `Control/Flag.cs` (`AddFlagControl`) | `<FlagControl ID="FlagPopUnder" ...>` in `TransactionView.razor` (file removed) |
| `Control/DefaultValues.cs`, `Control/SelectedValues.cs`, `Control/Events.cs`, `Control/Properties.cs`, `Control/IDisposable.cs`, `Control/JavaScript.cs` | same files, ported |
| `Helpers/GridViewColumnHelper.cs` (`AddColumns`, `AddTemplateFields`, `JournalViewActionTemplate`) | same file; columns are `MixERPGridColumn`s, templates are `RenderFragment`s |
| `TransactionViewFactory.js` (embedded) | `wwwroot/TransactionViewFactory.js` (handlers wrapped in `transactionViewInit()`, re-run after each grid bind) |
| `app.config` (empty assemblyBinding) | deleted (binding redirects do not apply on .NET) |

## Static-id contract (used by scripts; must not change)

`AddNewButton`, `FlagButton`, `ApproveButton`, `RejectButton`, `PrintButton`, `DateFromDateTextBox`, `DateToDateTextBox`,
`TransactionGridView`, `SelectedValuesHidden`, `FlagPopUnder`.

## Column-position contract (TransactionViewFactory.js and host scripts)

1 = Actions, 2 = Select (checkbox), 3 = Id (TransactionMasterId), 4 = TranCode, 5 = Book, ... FlagBg and FlagFg stay
the last two columns (read by `createFlaggedRows`).

## Host contract

- `builder.Services.AddScoped<ClientPageRegistry>()`
- `builder.Services.AddRazorComponents().AddInteractiveServerComponents()`
- `app.MapStaticAssets()` (or `app.UseStaticFiles()`) so `_content/MixERP.Net.WebControls.TransactionViewFactory/` is served
- Render the component with `@rendermode InteractiveServer`
- Wrap the component in an `<ErrorBoundary>`: `GetJournalView` / `TransactionGovernor.Flags.CreateFlag` exceptions
  previously went to the error page and are not swallowed here.
- Host JS globals expected (unchanged from WebForms): jQuery, `$.notify`, `printGridView`, `createFlaggedRows`,
  `getSelectedCheckBoxItemIds`, `toogleSelection`, `parseFloat2`, `showWindow`, `popUnder`, `now`, `user`, `office`,
  and the i18n `Resources.js` (`Resources.Titles.NothingSelected()`).
- **Grid element is replaced on every bind.** WebForms re-ran all page scripts on each full postback; here the Show
  button and the flag update re-bind the grid in place and Blazor renders a NEW `<table id="TransactionGridView">`
  (the wrapper has `@key`, so stale flag row colours never survive). Host scripts must NOT cache
  `$("#TransactionGridView")` at page load: look it up when used, use delegated handlers
  (`$(document).on('click', '#TransactionGridView tr', ...)`), or re-bind on the
  `transactionview:rebound` document event that `transactionViewInit()` triggers after every bind
  (handler signature `function (e, grid)`). This affects `Modules/Finance/Scripts/VoucherVerification.ascx.js`
  (`var transactionGridView = $("#TransactionGridView")` used by Approve/Reject and the Ctrl+digit shortcut) —
  fix it in the FrontEnd step.
- Filter inputs are bound on `change` (no server round trip per keystroke); values are read when Show / Flag run.
  The Show button is `type="button"`, so pressing Enter in a filter field no longer posts the page.

## Consumers (migrated in the FrontEnd step, not here)

- `FrontEnd/MixERP.Net.FrontEnd/Modules/Finance/JournalVoucher.ascx.cs`
- `FrontEnd/MixERP.Net.FrontEnd/Modules/Finance/VoucherVerification.ascx.cs`

Both use `new TransactionView { ... }; Controls.Add(view)` and become `<TransactionView ... />` markup.

## Parity

- Routes/endpoints: the only endpoint was the embedded WebResource URL for the script → now the static web asset above.
  Server round trips (Show click, Flag Updated) are `@onclick` / EventCallback. Outbound client URLs are unchanged:
  `Confirmation/JournalVoucher.mix?TranId=`, `Reports/GLAdviceReport.mix?TranId=`, `Reports/StockTransactionReport.mix?TranId=`,
  `/Reports/Print.html`, `/Reports/Assets/Header.aspx`, `AddNewPath`.
- Background jobs / startup tasks / cache invalidation: none.
- Authentication/authorization: none in the control; it inherits the host page's authorization. `UserId`, `OfficeId`
  and `Catalog` still scope `GetJournalView` and `CreateFlag`.
- Localization: all `Titles.*` keys are read from `MixERP.Net.i18n.Resources` at render time.
