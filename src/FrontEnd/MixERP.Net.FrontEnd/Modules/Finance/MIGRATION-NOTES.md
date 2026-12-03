# MixERP.Net.Core.Modules.Finance — migration notes

WebForms module (32 `.ascx`, 5 `.asmx` / 23 web methods, SignalR 2 hub) → `net10.0-windows` Razor class library
(Blazor Server components + ASMX-compatible minimal-API endpoints + ASP.NET Core SignalR hub).

## HOST WIRING (for the final host-wiring step — the module does not edit the host)

1. `MixERP.Net.FrontEnd.csproj`: `<ProjectReference Include="Modules\Finance\MixERP.Net.Core.Modules.Finance.csproj" />`.
2. `ModuleRegistry.Assemblies` (Router `AdditionalAssemblies` + `MapRazorComponents().AddAdditionalAssemblies`):
   `typeof(MixERP.Net.Core.Modules.Finance.Index).Assembly`.
3. At the MODULE WIRING POINT (after `UseAuthentication`/`UseAuthorization`/`UseSession`):
   ```csharp
   using MixERP.Net.Core.Modules.Finance;          // FinanceServiceEndpoints
   using MixERP.Net.Core.Modules.Finance.Hubs;     // DayOperationHub
   app.MapFinanceEndpoints();                       // = MapFinanceServices(): 23 /Modules/Finance/Services/*.asmx/<Method> endpoints, all RequireAuthorization()
   app.MapHub<DayOperationHub>(FinanceServiceEndpoints.DayOperationHubPath);   // "/signalr/dayOperationHub"
   ```
4. `AddFinanceServices(IServiceCollection)` is **not required** and was not created — the module owns no DI services
   (endpoint classes are static; `IHubContext<DayOperationHub>` comes from the host's `AddSignalR()`).
5. Static assets: served by the host's `UseStaticFiles`/`MapStaticAssets` at
   `/_content/MixERP.Net.Core.Modules.Finance/scripts/...` (JournalVoucher, AccountStatement, UpdateExchangeRates, VoucherVerification).
6. Publish: the host must copy `Modules/Finance/Reports/Source/**` (report XML definitions, resolved from the host content root).
7. Widget: `MixERP.Net.Core.Modules.Finance.Widgets.WorkflowWidget` (`[WidgetSource("/Modules/Finance/Widgets/WorkflowWidget.ascx")]`), discovered via the module assembly.

## Route table (31 routable components, all `@attribute [Authorize]`)

Index, JournalVoucher, Entry/JournalVoucher, Confirmation/JournalVoucher, VoucherVerification, UpdateExchangeRates,
EODOperation, StandingInstructions, Reports/{AccountStatement, AccountStatementPopup, AccountStatementReport,
BalanceSheet, BalanceSheetReport, CashFlow, GLAdviceReport, ProfitAndLossAccount, RetainedEarnings,
RetainedEarningsPopup, RetainedEarningsReport, StockTransactionReport, TrialBalance, TrialBalanceReport},
Setup/{AgeingSlabs, BankAccounts, COA, CashFlowHeadings, CashFlowSetup, CostCenters, Currencies, MerchantFeeSetup,
PaymentCards} — each at `/Modules/Finance/<path>.mix`.

## Parity enumeration (4 categories)

1. Routes/endpoints: 32 `.ascx` → 31 `@page` components + 1 widget; 5 `.asmx` → 23 endpoints (same URLs, `{"d":…}` envelope); 1 hub.
2. Background jobs/startup: none in the module; EOD is user-triggered via the hub; application-dates cache mutation preserved (see task 79 section).
3. AuthN/AuthZ: `[Authorize]` on every page, `.RequireAuthorization()` on every endpoint, `[Authorize]` + login/IsAdmin/Elevated checks on the hub, admin-only `InitializeEODOperation`, confidential-account filtering for non-admins, `ITransaction` kept on EODOperation / Entry/JournalVoucher / UpdateExchangeRates / VoucherVerification, `IsRestrictedMode` passed to the Checklist.
4. Localization: all `Titles.*`/`Warnings.*` keys of the original code/markup are still used (remaining keys live in the unchanged report XML); client-side `Resources.*` calls and TrialBalance JS vars kept.

## Open issues for other owners (not fixable inside this module)

- **TransactionViewFactory library** (`wwwroot/TransactionViewFactory.js`) opened relative `Reports/GLAdviceReport.mix`,
  `Reports/StockTransactionReport.mix` and navigated to `Confirmation/JournalVoucher.mix`. Under the host's `<base href="/">`
  these resolved to `/Reports/...` instead of `/Modules/<Module>/Reports/...`. FIXED during the Finance migration with a minimal
  library change: a `resolvePageRelativeUrl(path)` helper resolves them against the current page's folder (restores the
  WebForms semantics for every consumer — Finance, Sales, Purchase, Inventory). Library owner: please keep this.
- **Host**: start-up jQuery bindings (`.date` shortcuts, Semantic UI tabs, `input.integer` formatting) are lost when an
  interactive page re-renders after the circuit starts; the host should expose a re-bind function (see specialist 6 section).
- Original `Scripts/JournalVoucher.ascx.js` referenced by `JournalVoucher.ascx` never existed (404 in the original) — reference dropped.
- `StandingInstructions.mix` is not present in `SQL/Menu.sql` (unchanged behaviour).


## Project conversion (tasks 1–6)
* `MixERP.Net.Core.Modules.Finance.csproj` is SDK-style `Microsoft.NET.Sdk.Razor`, `net10.0-windows` +
  `EnableWindowsTargeting=true` (references the net10.0-windows `MixERP.Net.FrontEnd.Shared` and
  `MixERP.Net.WebControls.TransactionChecklist`), `FrameworkReference Microsoft.AspNetCore.App`, `ImplicitUsings=disable`
  (same as `MixERP.Net.FrontEnd.Shared`), signed with `Mix Open Foundation.snk`. Output goes to the default `bin/`/`obj/`
  (the legacy `OutputPath ..\..\bin\` into the host folder was dropped).
* `Properties/AssemblyInfo.cs` → csproj properties (Title/Product, Company, Copyright, NeutralLanguage `en`,
  Version/FileVersion `1.2.0.1`, InformationalVersion `1.2.0.1 RC`) + `AssemblyAttribute`s (CLSCompliant(true),
  ComVisible(false), Guid `08e9b2ed-4c10-49b4-a7fc-9f20105b8324`).
* ProjectReference to the host `MixERP.Net.FrontEnd.csproj` replaced by `MixERP.Net.FrontEnd.Shared.csproj` (no reverse
  reference to the host). `MixERP.net.Common` path fixed to the on-disk casing `MixERP.Net.Common`.
* Packages: `Newtonsoft.Json` 6.0.4 → 13.0.4, `Serilog` 1.5.7 (+ `Serilog.FullNetFx`) → 4.4.1 (solution-wide versions).
  Removed: `Microsoft.AspNet.SignalR`, `.Core`, `.SystemWeb`, `.JS` 2.2.0 (→ ASP.NET Core SignalR from the shared
  framework), `Microsoft.Owin`, `Microsoft.Owin.Host.SystemWeb`, `Microsoft.Owin.Security` 2.1.0, `Owin` 1.0 (no OWIN
  pipeline; the hub is mapped by the host with `app.MapHub<DayOperationHub>("/signalr/dayOperationHub")`), `jQuery` 1.6.4
  content package (the host delivers jQuery and the `/scripts/mixerp/signalr-hubs.js` façade that exposes
  `$.connection.dayOperationHub`). `packages.config` deleted. All framework `<Reference>`s (System.Web*, System.Configuration,
  System.Drawing, System.EnterpriseServices, …) dropped; no SystemWebAdapters.

## Removed configuration (task 7)
* `Web.config`: `<compilation debug targetFramework=4.5.1>`, `<httpRuntime targetFramework=4.5>` and binding redirects for
  `System.Web.Razor`, `System.Web.WebPages.Razor`, `System.Web.WebPages` 3.0 — WebForms/IIS build settings with no
  ASP.NET Core equivalent; binding redirects do not apply on .NET. Deleted.
* `Web.Debug.config` / `Web.Release.config`: template XDT transforms with only commented examples. Deleted.
* `Services/web.config`: `<customErrors mode="Off"/>` for the ASMX folder (clients received the exception message). The
  Shared `AsmxEndpoint` already returns `500 {"Message", ...}` with the exception message, so behaviour is unchanged. Deleted.
* The module reads no appSettings/connection strings → no appsettings file needed.

## Static assets (tasks 9–13)
| Original | New file | URL |
|---|---|---|
| `Scripts/Entry/JournalVoucher.js` | `wwwroot/scripts/entry/JournalVoucher.js` (unchanged; URLs already absolute) | `/_content/MixERP.Net.Core.Modules.Finance/scripts/entry/JournalVoucher.js` |
| `Scripts/Reports/AccountStatement.js` | `wwwroot/scripts/reports/AccountStatement.js` (print URL made absolute: `/Modules/Finance/Reports/AccountStatementReport.mix?...`) | `/_content/MixERP.Net.Core.Modules.Finance/scripts/reports/AccountStatement.js` |
| `Scripts/UpdateExchangeRates.js` | `wwwroot/scripts/UpdateExchangeRates.js` (unchanged) | `/_content/MixERP.Net.Core.Modules.Finance/scripts/UpdateExchangeRates.js` |
| `Scripts/VoucherVerification.ascx.js` | `wwwroot/scripts/VoucherVerification.ascx.js` — contract (g): no element cached at load (`#TransactionGridView`, `#ActionModal`, `#ReasonTextArea` looked up at use time; `#ApproveButton`/`#RejectButton`/`#VerifyButton` clicks delegated to `document`); same behaviour, shortcuts and endpoints | `/_content/MixERP.Net.Core.Modules.Finance/scripts/VoucherVerification.ascx.js` |
* Deleted vendored NuGet content `Scripts/jquery-1.6.4{,.min,-vsdoc}.js`, `Scripts/jquery.signalR-2.2.0{,.min}.js`
  (referenced by no Finance markup/JS; the host serves jQuery and the SignalR façade). `Scripts/` removed.

## Content files (tasks 14–15)
* `Reports/Source/Transactions.{AccountStatement,BalanceSheet,GLEntry,RetainedEarnings,StockTransaction,TrialBalance}.xml`
  stay in place as `None` items (not compiled/embedded). They are addressed as `~/Modules/Finance/Reports/Source/*.xml`
  and resolved by ReportEngine via `PageUtility.MapPath` against the HOST content root
  (`FrontEnd/MixERP.Net.FrontEnd`, which physically contains `Modules/Finance/`). **Publish implication:** the host publish
  must copy `Modules/Finance/Reports/Source/**` into its output (the host excludes `Modules/**` from its default items).
* `Package.xml`, `SQL/Menu.sql`, `SQL/Module.sql`, `Mix Open Foundation.snk` unchanged (`None`).

## ASMX services → `AsmxEndpoint.MapAsmx` endpoints (specialist 2, tasks 16–41, 77, 81, 83, 84)
* The 5 script services (`Services/AccountData.asmx`, `CurrencyData.asmx`, `EODOperation.asmx`, `Transactions.asmx`,
  `Services/Entry/JournalVoucher.asmx`) were ported to plain static classes with the same names and namespaces
  (`Services/AccountData.cs`, `Services/CurrencyData.cs`, `Services/EODOperation.cs`, `Services/Transactions.cs`,
  `Services/Entry/JournalVoucher.cs`); every method body is unchanged apart from the `WebService` base/attributes. The
  `.asmx` + `.asmx.cs` originals were deleted.
* `Services/FinanceServiceEndpoints.cs` (namespace `MixERP.Net.Core.Modules.Finance`, `[CLSCompliant(false)]`):
  * `public static IEndpointRouteBuilder MapFinanceServices(this IEndpointRouteBuilder)` — maps the 23 URLs below with
    `AsmxEndpoint.MapAsmx` (GET + POST, `{"d": ...}` / `500 {"Message", ...}` envelope, JSON-body parameter binding by
    name, case-insensitive), each `.RequireAuthorization()` (the services sat under the deny-anonymous `Modules/` folder).
  * `public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder)` — calls `MapFinanceServices()`.
  * `public const string DayOperationHubPath = "/signalr/dayOperationHub"`.
* Current user / catalog: `AppUsers.GetCurrent()` / `AppUsers.GetCurrentUserDB()` as before (request-scoped through the
  host's `HttpContextProvider`, which is available inside minimal-API endpoints).
* `System.Web.UI.WebControls.ListItem` → `Services/Models/ListItem.cs` (`MixERP.Net.Core.Modules.Finance.Services.Models`):
  `Text`, `Value`, `Selected` (false), `Enabled` (true), PascalCase on the wire; `Text`/`Value` fall back to each other
  when null, as the WebForms ListItem did. The WebForms `Attributes` collection (always empty here, never read by the
  clients) is no longer serialized.
* `Entry/JournalVoucher.Save`: `JavaScriptSerializer.Deserialize<dynamic>(data)` → Newtonsoft `JArray` read with
  `DateParseHandling.None` / `FloatParseHandling.Decimal` (JavaScriptSerializer kept strings verbatim and produced
  `decimal` for non-integers); `item[0..4]` → strings, `item[5..9]` → `Conversion.TryCastDecimal` as before. An empty/blank
  `data` now yields an empty detail list (→ `Transaction.Add` throws `Errors.NoTransactionToPost`) instead of a
  null-reference error; both are a 500 to the client. `valueDate`/`bookDate` are bound by `AsmxEndpoint`
  (`JSON.stringify(Date)` ISO strings → `DateTime.Parse(invariant)`, the JavaScriptSerializer string → DateTime conversion).
* Authorization rules kept: `InitializeEODOperation` returns `false` for non-admins; `GetAccounts`/`ListAccounts` return
  only non-confidential accounts to non-admins (`GetAccounts` additionally honours
  `DbConfig.GetSwitch(catalog, "AllowParentAccountInGLTransaction")`); `HasBalance` negative credit →
  `MixERPException(Warnings.NegativeValueSupplied)`; `Reconcile` after the fiscal-year end → `MixERPException(Warnings.InvalidDate)`.
* Serilog static `Log.Warning(...)` + rethrow kept verbatim in `InitializeEODOperation`, `StartNewDay`, `Approve`,
  `Reject`, `Save`.

| URL | Handler |
|---|---|
| `/Modules/Finance/Services/AccountData.asmx/AccountNumberExists` | `AccountData.AccountNumberExists(string accountNumber)` |
| `/Modules/Finance/Services/AccountData.asmx/CashRepositoryCodeExists` | `AccountData.CashRepositoryCodeExists(string cashRepositoryCode)` |
| `/Modules/Finance/Services/AccountData.asmx/GetAccounts` | `AccountData.GetAccounts()` |
| `/Modules/Finance/Services/AccountData.asmx/GetCashRepositories` | `AccountData.GetCashRepositories()` |
| `/Modules/Finance/Services/AccountData.asmx/GetCashRepositoriesByAccountNumber` | `AccountData.GetCashRepositoriesByAccountNumber(string accountNumber)` |
| `/Modules/Finance/Services/AccountData.asmx/GetCashRepositoryBalance` | `AccountData.GetCashRepositoryBalance(int cashRepositoryId, string currencyCode)` |
| `/Modules/Finance/Services/AccountData.asmx/GetCostCenters` | `AccountData.GetCostCenters()` (also used by StockTransactionFactory) |
| `/Modules/Finance/Services/AccountData.asmx/GetCurrencies` | `AccountData.GetCurrencies()` |
| `/Modules/Finance/Services/AccountData.asmx/GetCurrenciesByAccountNumber` | `AccountData.GetCurrenciesByAccountNumber(string accountNumber)` |
| `/Modules/Finance/Services/AccountData.asmx/HasBalance` | `AccountData.HasBalance(string cashRepositoryCode, string currencyCode, decimal credit)` |
| `/Modules/Finance/Services/AccountData.asmx/IsCashAccount` | `AccountData.IsCashAccount(string accountNumber)` |
| `/Modules/Finance/Services/AccountData.asmx/ListAccounts` | `AccountData.ListAccounts()` |
| `/Modules/Finance/Services/CurrencyData.asmx/GetExchangeCurrencies` | `CurrencyData.GetExchangeCurrencies()` |
| `/Modules/Finance/Services/CurrencyData.asmx/GetExchangeRates` | `CurrencyData.GetExchangeRates(string moduleName)` (`Type.GetType` of the assembly-qualified converter name; needs the host's force-loaded CurrencyConversion.* assemblies) |
| `/Modules/Finance/Services/CurrencyData.asmx/GetModules` | `CurrencyData.GetModules()` |
| `/Modules/Finance/Services/CurrencyData.asmx/SaveExchangeRates` | `CurrencyData.SaveExchangeRates(List<Data.Models.ExchangeRate> exchangeRates)` |
| `/Modules/Finance/Services/EODOperation.asmx/InitializeEODOperation` | `EODOperation.InitializeEODOperation()` |
| `/Modules/Finance/Services/EODOperation.asmx/StartNewDay` | `EODOperation.StartNewDay()` (void → `{"d":null}`) |
| `/Modules/Finance/Services/Entry/JournalVoucher.asmx/Save` | `Entry.JournalVoucher.Save(DateTime valueDate, DateTime bookDate, string referenceNumber, string data, int costCenterId, string attachmentsJSON)` |
| `/Modules/Finance/Services/Transactions.asmx/Approve` | `Transactions.Approve(long tranId, string reason)` (void) |
| `/Modules/Finance/Services/Transactions.asmx/GetExchangeRate` | `Transactions.GetExchangeRate(string currencyCode)` |
| `/Modules/Finance/Services/Transactions.asmx/Reject` | `Transactions.Reject(long tranId, string reason)` (void) |
| `/Modules/Finance/Services/Transactions.asmx/Reconcile` | `Transactions.Reconcile(string tranCode, int year, int month, int day)` |

## SignalR hub (task 42, 82)
* `Hubs/DayOperationHub.cs` → ASP.NET Core `Microsoft.AspNetCore.SignalR.Hub`: `public`, `[CLSCompliant(false)]`,
  `[Authorize]`, same namespace/class name. Host maps it:
  `app.MapHub<MixERP.Net.Core.Modules.Finance.Hubs.DayOperationHub>(FinanceServiceEndpoints.DayOperationHubPath)`
  (`/signalr/dayOperationHub`, the URL the `signalr-hubs.js` façade derives for `$.connection.dayOperationHub`).
* `public async Task PerformEOD()` (page script `server.performEOD()` → façade invokes `PerformEOD`).
  `IsValidRequestAsync()`: `await Task.Delay(2000)` (was `Thread.Sleep(2000)`), `Context == null` or global login id
  (`Conversion.TryCastLong(Context.User.Identity.Name)`) `<= 0` → `getNotification(Warnings.AccessIsDenied)` + false;
  not `IsAdmin` → false; not `Elevated` → false. Invalid → `getNotification(AccessIsDenied, AccessIsDenied)`.
* Catalog and login id come from `AppUsers.GetCurrent(globalLoginId)` (the legacy hub read the request-scoped
  `AppUsers.GetCurrent()`; the request context is not reliable inside a Core hub invocation — same as host `UpdateHub`).
* `Data.EODOperation.Perform` is synchronous and long-running (CommandTimeout 3600); it runs in `Task.Run`, and every
  `NotificationReceived` notice is sent immediately through the injected `IHubContext<DayOperationHub>` to the calling
  connection (`Clients.Client(Context.ConnectionId).SendAsync("getNotification", e.AdditionalInformation, e.Condition)`);
  the sends are collected and awaited before `PerformEOD` returns (send failures logged with `Log.Warning`). No
  `.Wait()`/`.Result`. An exception from `Perform` propagates to the client as a hub invocation error, as in SignalR 2.

## Service registration (task 43)
* **`AddFinanceServices` not required — no module services.** `IHubContext<DayOperationHub>` comes from the host's
  `AddSignalR()`; the endpoint classes are static; `AppUsers`/`HttpContextProvider` are configured by the host.

## Background jobs / startup / cache behaviour (task 79)
* The module has no scheduled jobs, hosted services or startup tasks; the EOD is user-triggered through the hub.
* Application-dates cache mutation preserved: `InitializeEODOperation` → clone of the office's `FrequencyDates` with
  `ForcedLogOffTimestamp = DateTime.Now.AddMinutes(2)`, `NewDayStarted = false` → `Dates.SetApplicationDates(catalog, ...)`
  (drives the host force-logoff checks in `MixERPPageGuard`); `StartNewDay` → `NewDayStarted = true` →
  `Dates.SetApplicationDates`.

## Transaction / workflow pages + dashboard widget (specialist 4, tasks 55–61)

| Original `.ascx` | Component | Route / source | Base, markers | Render mode |
|---|---|---|---|---|
| `JournalVoucher.ascx` | `JournalVoucher.razor` (`…Finance.JournalVoucher`) | `/Modules/Finance/JournalVoucher.mix` | `MixERPUserControl` | InteractiveServer (`<ErrorBoundary><TransactionView …/>`) |
| `Entry/JournalVoucher.ascx` | `Entry/JournalVoucher.razor` (`…Finance.Entry.JournalVoucher`) | `/Modules/Finance/Entry/JournalVoucher.mix` | `MixERPUserControl`, `ITransaction`, ctor `OverridePath = "/Modules/Finance/JournalVoucher.mix"` | **static SSR** (see below) |
| `Confirmation/JournalVoucher.ascx` | `Confirmation/JournalVoucher.razor` (`…Finance.Confirmation.JournalVoucher`) | `/Modules/Finance/Confirmation/JournalVoucher.mix` | `TransactionCheckListControl`, ctor `OverridePath`, `RestrictedTransactionMode = IsRestrictedMode` | InteractiveServer (`<Checklist …/>`) |
| `VoucherVerification.ascx` | `VoucherVerification.razor` | `/Modules/Finance/VoucherVerification.mix` | `MixERPUserControl`, `ITransaction` | InteractiveServer (`<ErrorBoundary><TransactionView …/>` + `#ActionModal`) |
| `UpdateExchangeRates.ascx` | `UpdateExchangeRates.razor` | `/Modules/Finance/UpdateExchangeRates.mix` | `MixERPUserControl`, `ITransaction` | static SSR |
| `EODOperation.ascx` | `EODOperation.razor` | `/Modules/Finance/EODOperation.mix` | `MixERPUserControl`, `ITransaction` | static SSR |
| `Widgets/WorkflowWidget.ascx` | `Widgets/WorkflowWidget.razor` | `[WidgetSource("/Modules/Finance/Widgets/WorkflowWidget.ascx")]`, no `@page` | `MixERPWidget` (Framework) | static (dashboard) |

All routable components carry `@attribute [Authorize]`.

* **JournalVoucher.ascx dead script reference.** The original `<script src="Scripts/JournalVoucher.ascx.js">` pointed at a
  file that never existed in the project (the request 404'd in the original). It is dropped; no behaviour is lost.
* **JournalVoucher AddNewPath** was the relative `Entry/JournalVoucher.mix` (resolved against `/Modules/Finance/` by the
  browser); it is `/Modules/Finance/Entry/JournalVoucher.mix` now because of `<base href="/">`.
* **Entry/JournalVoucher render mode — static SSR (deviation from the planned InteractiveServer).** The WebForms page had
  no server event at all (it never posted back): `wwwroot/scripts/entry/JournalVoucher.js` drives everything
  (AccountData.asmx lookups, grid rows, `Entry/JournalVoucher.asmx/Save`, redirect to
  `/Modules/Finance/Confirmation/JournalVoucher.mix?TranId=`). That script caches `$("#AddInputButton")`,
  `$("#TransactionGridView")`, `$("#ValueDateTextBox")`, … when it runs and binds handlers to them. An interactive render
  replaces the prerendered DOM, which would leave every cached reference and handler pointing at detached elements.
  The page is therefore a plain render, as the WebForms page was (same precedent as `BackOffice/AttachmentManager`).
  `<DateTextBox>` (Mode=Today, validators not enabled — as in the original) and `<Attachment>` both support static
  rendering: the datepicker and AttachmentFactory scripts are emitted by the layout's `ClientScriptsOutlet`.
* **VoucherVerification** keeps the `AddModal()` markup (`#ActionModal`, `#ReasonTextArea`, `#VerifyButton`). Its
  script (`/_content/MixERP.Net.Core.Modules.Finance/scripts/VoucherVerification.ascx.js`, was
  `/Modules/Finance/Scripts/VoucherVerification.ascx.js`) uses delegated handlers / lookups at use time, so it survives
  the interactive render and the TransactionView grid re-binds.
* **EODOperation** — markup ported from the `HtmlGenericControl` tree in the original order (`HtmlGenericControl()`
  without a tag name rendered `<span>`, kept for the "about initializing" header icon/content; `Literal` texts are
  rendered raw, `InnerText` encoded). The 175-line inline script is kept verbatim in `BottomScriptContentPlaceholder`.
  It works unchanged against the host SignalR façade (`/scripts/mixerp/signalr-hubs.js`): `dayOperationHub` is listed
  in `ModuleHubs`; `client.getNotification` assigned after `$.connection.hub.start()` is subscribed and connected on
  demand; `server.performEOD()` → `invoke("PerformEOD")`; `baseHub.server.terminate(progress)` → host `BaseHub.Terminate`.
  `connectionListener()` / `terminateListener(c)` are called by the BackendMaster/MixERPMaster SignalR script.
  Host requirement: `app.MapHub<DayOperationHub>(FinanceServiceEndpoints.DayOperationHubPath)`.
* **UpdateExchangeRates** — the inline `<style>` moved to `StyleSheetContentPlaceholder`; the script reference was the
  relative `Scripts/UpdateExchangeRates.js` → `/_content/MixERP.Net.Core.Modules.Finance/scripts/UpdateExchangeRates.js`.
* **WorkflowWidget** — `HtmlControlHelper.AddListItem` → `<li>{title} : {count}</li>` (encoded) for the 7 counters of
  `Workflow.GetWorkflowModel(catalog)`; `OnControlLoad` is invoked by the `MixERPWidget` base (never by the component).

## Interactive financial statements (specialist 6, tasks 68–75)
| Original | Component(s) | Route | Layout |
|---|---|---|---|
| `Reports/AccountStatement.ascx` (+ .cs) | `Reports/AccountStatementBase.cs` + `AccountStatementBase.razor` (all logic + `Placeholder1` markup), `Reports/AccountStatement.razor` | `/Modules/Finance/Reports/AccountStatement.mix` | BackendMaster |
| `Reports/AccountStatementPopup.ascx` (reused AccountStatement.ascx.cs) | `Reports/AccountStatementPopup.razor` (inherits `AccountStatementBase`, `<div style="padding: 24px;">`) | `/Modules/Finance/Reports/AccountStatementPopup.mix` | MixERPBlankMaster |
| `Reports/BalanceSheet.ascx` | `Reports/BalanceSheet.razor` | `/Modules/Finance/Reports/BalanceSheet.mix` | BackendMaster |
| `Reports/CashFlow.ascx` | `Reports/CashFlow.razor` | `/Modules/Finance/Reports/CashFlow.mix` | BackendMaster |
| `Reports/ProfitAndLossAccount.ascx` | `Reports/ProfitAndLossAccount.razor` | `/Modules/Finance/Reports/ProfitAndLossAccount.mix` | BackendMaster |
| `Reports/RetainedEarnings.ascx` | `Reports/RetainedEarningsBase.cs` + `RetainedEarningsBase.razor`, `Reports/RetainedEarnings.razor` | `/Modules/Finance/Reports/RetainedEarnings.mix` | BackendMaster |
| `Reports/RetainedEarningsPopup.ascx` (reused RetainedEarnings.ascx.cs) | `Reports/RetainedEarningsPopup.razor` (inherits `RetainedEarningsBase`) | `/Modules/Finance/Reports/RetainedEarningsPopup.mix` | MixERPBlankMaster |
| `Reports/TrialBalance.ascx` | `Reports/TrialBalance.razor` | `/Modules/Finance/Reports/TrialBalance.mix` | BackendMaster |

* All are `@rendermode InteractiveServer` (server Show button, FlagControl `Updated`), `@attribute [Authorize]`,
  `@inherits MixERPUserControl` (directly or through the two bases). `if (!IsPostBack) BindGrid()` → bound once in
  `OnControlLoad`; Show (and Flag update) re-bind.
* Posted values: the date pickers (jQuery UI), the cascading account select, the check box scripts and
  `getSelectedItems()` write the inputs through jQuery (no native event), so each server handler first reads the current
  input values (`ReportPageHelper.ReadValuesAsync`, JS `eval` of a `getElementById(...).value` map — the same technique
  as TransactionView) — the equivalent of the posted form.
* DateTextBox initial dates: the WebForms `OfficeId`/`Mode` setters filled the text before `OnControlLoad` bound the
  grid; `ReportPageHelper.GetFrequencyDateText` computes the same `DatePersister` frequency date (`ToShortDateString()`)
  and the page passes it as `Text` (the Blazor DateTextBox then keeps the parent value).
* Grids: bound-field GridViews (StatementGridView, BalanceSheetGridView, RetainedEarningsGridView) and the
  MixERPGridView TrialBalanceGridView → `<MixERPGridView AutoGenerateColumns="false" Columns=...>` (same ids, CSS
  classes, header texts, `{0:d}`/`{0:N}`, `text right`, header in `<thead>`). A plain GridView without rows rendered
  nothing, so those three render the component only when there are rows (TrialBalance keeps MixERPGridView's
  "no record found" row, as before). The auto-generated GridViews of CashFlow / ProfitAndLossAccount →
  `Reports/AutoGeneratedGridView` (column-name headers, encoded value text, `&nbsp;` for empty, disabled check box for
  Boolean columns, TableCell.Text semantics so the ported RowDataBound `ToFormattedNumber("{0:N}")` loop behaves as
  before, header in `<thead>`).
* Page scripts and interactive rendering: the circuit replaces the prerendered DOM and every Show renders a new grid
  (each grid is `@key`ed by a bind counter). The inline scripts' document-ready grid decorations became global
  functions guarded by a `data-decorated` attribute (`balanceSheetDecorateGrid`, `cashFlowDecorateGrid`,
  `plAccountDecorateGrid`, `trialBalanceDecorateGrid`), still run on document ready and invoked by the component after
  its first interactive render and after each new grid; Print/check box handlers are delegated to `document` and look
  elements up when used. `wwwroot/scripts/reports/AccountStatement.js` caches no element (lookup functions), delegates
  the row/print-icon/Print clicks and exposes `accountStatementInitialize(reinitialize)` (tabs + number inputs when
  re-initializing, account list, cascading pair, flagged rows) and `accountStatementGridRebound()`; the print-icon
  handler is scoped to `#StatementGridView` (the original also matched the Print button's own icon and threw).
* Relative URLs made absolute (`<base href="/">`): BalanceSheet Print → `/Modules/Finance/Reports/BalanceSheetReport.mix?...`,
  RetainedEarnings Print → `/Modules/Finance/Reports/RetainedEarningsReport.mix?...`, TrialBalance Print →
  `/Modules/Finance/Reports/TrialBalanceReport.mix?...`; script `/_content/MixERP.Net.Core.Modules.Finance/scripts/reports/AccountStatement.js`.
  Tab anchors got `href="javascript:void(0);"`.
* Query auto-initialization through `NavigationManager`: AccountStatement(/Popup) `AccountNumber` / `AccountId`
  (`AccountHelper.GetAccountNumberByAccountId`) / `From` / `To` (returns early when neither account is given);
  RetainedEarnings(/Popup) `Date` / `Factor`.
* FlagControl `Updated` → `Flags.CreateFlag(catalog, userId, e.FlagId, "account_statement", "transaction_code", values of
  #SelectedValuesHidden)`, then the grid and the account overview are re-bound.
* **Original quirks preserved (recorded):** TrialBalance `FromDateTextBox.OfficeId = View.UserId` (the From date is the
  QuarterStartDate of the office whose id equals the user id); TrialBalance Print `zeroBalanceCheckBox.is("checked")`
  (missing colon → always false); RetainedEarningsPopup has no script (its Print button does nothing); AccountStatement
  date fields build a calendar icon that is never added; `TrialBalance_Vars` key and the misspelt
  `perviousPeriodLocalized` kept (registered through `ClientPageRegistry`, flushed in the circuit).
* Deliberate change: the account overview header/cell values (account name, codes) were written unencoded by
  `Literal`/`TableCell.Text`; they are HTML-encoded now (same text for normal data).
* Cross-cutting (host): after the circuit replaces the prerendered DOM, host document-ready bindings on elements inside
  interactive pages (`.date` keyboard shortcuts, Semantic UI tabs, `input.integer` number formatting) are lost unless the
  page re-binds them; AccountStatement re-binds tabs/number inputs itself, the `.date` shortcut handler is an anonymous
  host handler and cannot be re-run from a module.
