# MixERP.Net.WebControls.Common — migration notes (.NET Framework 4.5.1 → net10.0)

Target family: **Blazor Server**. The project is now a Razor class library (`Microsoft.NET.Sdk.Razor`,
`FrameworkReference Microsoft.AspNetCore.App`). The two WebForms server controls are Razor components.

## Project file
- SDK-style, `net10.0`, `GenerateAssemblyInfo=false` (Properties/AssemblyInfo.cs kept, incl. `CLSCompliant(true)`),
  strong-name signing kept (`Mix Open Foundation.snk`), ruleset and license-header link kept.
- Removed `System.Web`, `System.Web.Extensions`, `System.Drawing` (unused) and the in-box references.
- Fixed the case of the `MixERP.Net.Common` project reference path (`MixERP.net.Common` did not resolve on Linux).
- `app.config` retired: it only contained an empty `<assemblyBinding>`; binding redirects do not exist on .NET 10.

## DateTextBox (CompositeControl → `DateTextBox.razor` + `DateTextBox/*.cs` partials)
| Old (WebForms) | New (Blazor) |
|---|---|
| `<mixerp:DateTextBox ID=".." Mode="MonthStartDate" CssClass="date" Required="true" runat="server" />` | `<DateTextBox ID=".." Mode="FrequencyType.MonthStartDate" Required="true" OfficeId="@officeId" Catalog="@catalog" @bind-Text="value" />` |
| `textBox` (`TextBox`) | `textBox` (`ElementReference` of the `<input>`) |
| `compareValidator`, `maxDateCompareValidator` (`CompareValidator`), `requiredValidator` (`RequiredFieldValidator`) | same field names, type `DateValidator` (Id, CssClass, ErrorMessage, Operator, ValueToCompare, SetFocusOnError, IsValid, `Validate(text)`) |
| `Text` get/set | `[Parameter] Text` + `TextChanged` (two-way). Reading `Text` through `@ref` returns the live input value. |
| `Width` (`Unit`) | `string Width` (CSS length, e.g. `"300px"`) |
| `Disabled` | `[Parameter] Disabled` → `disabled` + `aspNetDisabled` class prefix (WebForms rendering) |
| `Page.Validate()` / `IsValid` | `component.Validate()` / `await component.ValidateAsync()` (focuses the input on error) / `IsValid` |
| `Dispose()` override | `IDisposable.Dispose()` (same idempotent guard, releases the child references) |
| `[ToolboxData]` | removed (designer-only) |

Behaviour preserved:
- Ids: input `id`/`name` = `ID`; validator spans `{ID}RequiredFieldValidator`, `{ID}CompareValidator`. Default class `date`.
- Render order: input, then (only when `EnableValidation`) the required span and the compare span; spans use
  `visibility:hidden;` while valid (Display=Static).
- Required is evaluated only when `Required`; the min-date compare only when `EnableValidation` (the validators the
  original added to its control tree). Validation runs on change (client validation) and through `Validate()`;
  the focus moves to the input (SetFocusOnError) only from `ValidateAsync()` — the submit path — as in WebForms.
- User input is parsed as a date only (no time part) in the current culture, like CompareValidator Type=Date.
- Consumers must call `Validate()`/`ValidateAsync()` before acting on a submit (there is no automatic `Page.IsValid`).
- `MinDate` set → compare `> MinDate` with `DateMustBeGreaterThan`; otherwise `> 1/1/1900` with `InvalidDate`.
- **Max date validator (original quirk, kept):** `maxDateCompareValidator` is built when `MaxDate` is set, but — as in the
  original — it is never added to the tree, rendered or evaluated, and its message formats `DateMustBeLessThan` with
  `MinDate`. The max date is still enforced client-side by the datepicker `maxDate` option.
- `InitializeDate()` is ported verbatim (all 8 frequency cases, `ToShortDateString()`). It runs when `OfficeId`/`Mode`
  are first supplied (OfficeId ≠ 0) or change — never on plain re-renders, so user input is not overwritten. If the
  parent supplies a new non-empty `Text` in the same parameter set, the explicit text wins (it was assigned after the
  setters in WebForms code-behind). The new value is raised through `TextChanged`.
- Extra markup attributes (e.g. `AssociatedControlId`) are captured but not rendered, like the original `Render`.
- Datepicker: `jQueryUI.AddjQueryUIDatePicker(ClientPageRegistry, ID, MinDate, MaxDate)` once in `OnInitialized`; static
  rendering emits it through the layout's `ClientPageRegistry.RenderScripts()`, interactive rendering executes it with
  `ClientPageRegistry.FlushAsync(IJSRuntime)` in `OnAfterRenderAsync(firstRender)`.

## MixERPGridView (GridView → `MixERPGridView.razor` + `MixERPGrid` engine)
| Old | New |
|---|---|
| `new MixERPGridView()` / `new MixERPGridView(false)` | `<MixERPGridView ... />` / `<MixERPGridView HtmlEncode="false" ... />` |
| `DataSource = x; DataBind();` | `DataSource="@x"` (re-binds when the reference changes) or `await grid.DataBindAsync()` |
| `CssClass` (default `"ui striped table "`, replaced when assigned) | `CssClass` (same semantics) |
| `GridLines` (`GridLines.None`) / `BorderStyle` | `MixERPGridLines` / `string BorderStyle` |
| `AutoGenerateColumns=false` + `Columns.Add(BoundField/TemplateField)` | `AutoGenerateColumns="false"` + `Columns` (`MixERPGridColumn`: HeaderText, DataField, DataFormatString, HtmlEncode, CellTemplate, HeaderTemplate, CSS) |
| `RowCreated`, `RowDataBound` (`GridViewRowEventArgs`) | `Action<MixERPGridRowEventArgs>` (`Row.RowType`, `RowIndex`, `DataItem`, mutable `Cells[i].Text/CssClass/Template`) |
| `DataBound` | `EventCallback DataBound` |
| `HeaderRow`, `Rows` | `HeaderRow`, `Rows` |
| `RowStyle.CssClass`, `AlternatingRowStyle.CssClass` | `RowCssClass`, `AlternatingRowCssClass` |
| `grid.RenderControl(htmlTextWriter)` (string rendering, e.g. ReportEngine, widgets) | `var g = new MixERPGrid(htmlEncode) { ... }; g.DataBind(); string html = g.RenderHtml();` |

Behaviour preserved (auto-generated columns): header cells `text left` (`text right` for Decimal/Double/Single); numeric
cells `text right` and, when non-zero, `ToString("N", CurrentCulture)` (zero keeps its text); DateTime cells `"D"` when
date-only else `"F"`; string cells encoded unless `HtmlEncode=false`; empty cells render `&nbsp;`; empty data renders
`EmptyDataText` (default `CommonResource.NoRecordFound`) in one cell spanning all columns; the header moves into `<thead>`
and `DataBound` is raised only when there are rows and a header row (original quirk kept). Auto-generated Boolean columns
render the GridView disabled check box (`<span class="aspNetDisabled"><input type="checkbox" disabled="disabled" …/></span>`);
auto-generated header text is the raw column name (not encoded), as in GridView.

`RowCreated` and `RowDataBound` are also raised for the empty data row (RowType = EmptyDataRow), as in GridView.
Difference: there is no Footer row type (the original never showed a footer). Paging (`PagerStyle`) is not part of the component; consumers page their data source.

## Helpers
- `Helpers/DatePersister.cs`: unchanged (per-catalog application-date cache via `ApplicationState.Dates`; entries with
  `NewDayStarted` are reloaded per office and the cache is persisted).
- `Helpers/jQueryUIHelper.cs`: empty namespace in the original; kept. The datepicker helper lives in
  `MixERP.Net.Common.jQueryHelper.jQueryUI`.

## Parity accounting
- Routes/endpoints: none (no `@page`, .ashx, .asmx or embedded web resources). Components are embedded by consumers.
- Not a web host: no Program.cs, wwwroot, web.config, packages.config or `_libs`.
- Background jobs: none. Cache invalidation lives in `DatePersister` (above).
- Authorization: none in this project; components inherit the host page's authorization.
- Localization: `CommonResource.RequiredField/DateMustBeGreaterThan/DateMustBeLessThan/InvalidDate/NoRecordFound` are read
  at parameter-set/bind time, so the current culture applies; date/number formatting uses `CurrentCulture`.

## Host contract
- Register `builder.Services.AddScoped<ClientPageRegistry>()`; render `@Registry.RenderScripts()` in the layout.
- Configure `CommonConfiguration.Configure(...)` and `I18nConfiguration.Configure(...)` at startup (datepicker parameters
  `DatePickerNumberOfMonths` / `DatePickerShowWeekNumber` and resources are read through them).
- Include jQuery, jQuery UI and the datepicker regional scripts.
- Interactive pages need `@rendermode InteractiveServer` for change/validation events.

## Consumer adaptation (done in each consumer's own migration step)
ScrudFactory (ItemSelector, ScrudForm GridPanel), ReportEngine (Report/Intializer), StockTransactionFactory,
StockAdjustmentFactory, StockTransactionViewFactory, TransactionViewFactory (GridPanel), and the FrontEnd modules
Finance (TrialBalance, …), Inventory (Adjustment, TransferRequest, AccountStatement), Sales (SalesByGeographyWidget),
Purchase and BackOffice (MenuAccess, DatabaseBackup): convert `<mixerp:DateTextBox>` markup and `new MixERPGridView()`
call sites as mapped above.
