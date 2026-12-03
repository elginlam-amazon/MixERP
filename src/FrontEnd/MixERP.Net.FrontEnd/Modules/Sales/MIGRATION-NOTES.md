# MixERP.Net.Core.Modules.Sales — migration notes

WebForms module (.NET Framework 4.5.1, 43 `.ascx` user controls + 8 `.asmx` script services) → Blazor Server
Razor class library (`Microsoft.NET.Sdk.Razor`, `net10.0-windows`, `EnableWindowsTargeting=true`).
Baseline commit: `4187d0d6c9cef5fba908bece247fdd06671a568a`. Follows the host MODULE CONTRACT
(`../../MIGRATION-NOTES.md`) and `../../../MixERP.Net.FrontEnd.Shared/MODULE-USAGE.md`.

## Project
* References `MixERP.Net.FrontEnd.Shared` instead of the host (no cycle). Other 15 ProjectReferences kept
  (`MixERP.net.Common` path fixed to `MixERP.Net.Common` for Linux case-sensitivity).
* `Serilog` 4.4.1 (same as the rest of the solution); `Serilog.FullNetFx` dropped (no modern build, no sink configured here).
* `Properties/AssemblyInfo.cs` kept (`GenerateAssemblyInfo=false`), plus `[assembly: SupportedOSPlatform("windows")]`.
* `Web.config`, `Web.Debug.config`, `Web.Release.config`, `Services/web.config`, `packages.config` deleted (compilation,
  httpRuntime, binding redirects and `customErrors` only — nothing to port; the `AsmxEndpoint` 500 envelope returns the message).
* `Package.xml`, `SQL/*.sql`, `Mix Open Foundation.snk` kept as `None` items.
* `Reports/Source/*.xml` (10 report definitions) stay in place and are copied to output/publish as
  `Modules/Sales/Reports/Source/*.xml` (resolved by `~/Modules/Sales/Reports/Source/X.xml` against the host content root).
  They are not static web assets.

## Static assets
`Scripts/` → `wwwroot/Scripts/` with `<StaticWebAssetBasePath>Modules/Sales</StaticWebAssetBasePath>`, so the original URLs
still work: `/Modules/Sales/Scripts/Entry/{Delivery,DirectSales,Order,Quotation,Receipt,Return}.js` and
`/Modules/Sales/Scripts/Widgets/SalesByGeographyWidget.ascx.js`. Every `src` in the components is absolute (`<base href="/">`).
Entry scripts of the 5 interactive entry pages bind the Save click with a delegated handler
(`$(document).off("click.salesEntry", "#SaveButton").on(...)`), because the interactive circuit replaces the prerendered markup.
Fallback if the base path is ever dropped: `_content/MixERP.Net.Core.Modules.Sales/Scripts/...`.

Entry/Receipt (static SSR) specifics:
* Script order changed: `Receipt.js` (BottomScriptContentPlaceholder) now runs BEFORE the PartyControl script and the
  datepicker registration (emitted by the layout's `ClientPageRegistry` outlet at the end of `#form1`). Nothing in
  `Receipt.js` depends on them at load time (`goButtonCallBack` is looked up on click; `url`/`data` are reassigned before
  each use; `#home` exists in the markup). Keep it that way — do not add load-time dependencies on PartyControl.js.
* The DateTextBox validator spans (`#PostedDateTextBoxRequiredFieldValidator`, `#PostedDateTextBoxCompareValidator`) are
  shown/hidden client-side by `Receipt.js` on change (the WebForms validators were client-side), because the component's
  server-side change validation needs a circuit and this page is static.

## Old → new map

### ASMX services (8 files, 15 methods) → `SalesEndpoints.MapSalesEndpoints()` (alias `MapSalesServices()`)
Each `.asmx.cs` became a static class with the same name/namespace (`Services/Entry/*.cs`, `Services/Receipt/*.cs`);
logic, guards, messages, `Log.Warning` + rethrow, parameter names and return types unchanged. All routes `.RequireAuthorization()`.

| URL | Method |
|---|---|
| `/Modules/Sales/Services/Entry/Delivery.asmx/Save` | `Delivery.Save` |
| `/Modules/Sales/Services/Entry/DirectSales.asmx/Save` | `DirectSales.Save` |
| `/Modules/Sales/Services/Entry/Order.asmx/Save` | `Order.Save` |
| `/Modules/Sales/Services/Entry/Quotation.asmx/Save` | `Quotation.Save` |
| `/Modules/Sales/Services/Entry/Return.asmx/Save` | `Return.Save` |
| `/Modules/Sales/Services/Receipt/Accounts.asmx/{GetBankAccounts,GetPaymentCards,GetMerchantFeeSetup,GetCashRepositories,GetCostCenters,GetFlags}` | `Accounts.*` |
| `/Modules/Sales/Services/Receipt/Currencies.asmx/{GetCurrencies,GetExchangeRate,GetHomeCurrency}` | `Currencies.*` |
| `/Modules/Sales/Services/Receipt/TransactionPosting.asmx/Save` | `TransactionPosting.Save` |

`System.Web.UI.WebControls.ListItem` → module DTO `Services/Receipt/ListItem` (`Text`, `Value`, `Selected`, `Enabled`), same JSON names.

### Pages (38 `@page` routes, all `@attribute [Authorize]`)
| Folder | Components | Base | Render mode |
|---|---|---|---|
| root | Delivery, DirectSales, Order, Quotation, Receipt, Return (`<StockTransactionView>` in `<ErrorBoundary>`) | `MixERPUserControl` | InteractiveServer |
| Entry | Delivery, DirectSales, Order, Quotation, Return (`<StockTransactionForm>`) | `MixERPUserControl`, `ITransaction` | InteractiveServer |
| Entry | Receipt (`<PartyControl>` + static receipt form + `Receipt.js`) | `MixERPUserControl`, `ITransaction` | static SSR |
| Confirmation | Delivery, DirectSales, Order, Quotation, Receipt, Return (`<Checklist>`) | `TransactionCheckListControl` | InteractiveServer |
| Setup | BonusSlabAssignment, BonusSlabDetails, BonusSlabs, LateFees, PaymentTerms, RecurringInvoiceSetup, RecurringInvoices, Salespersons, Teams (`<Scrud>`) | `MixERPUserControl` | InteractiveServer |
| Reports | CustomerInvoiceReport, CustomerReceiptReport, DeliveryNoteReport, DeliveryReport, DirectSalesInvoiceReport, ReceiptReport, SalesOrderReport, SalesQuotationReport, SalesReturnReport, TopSellingItemsFrame (`<WebReport>`, `@layout MixERPReportMaster`) | `MixERPUserControl` | static SSR |
| Reports | TopSellingItems (iframe to TopSellingItemsFrame, BackendMaster) | `MixERPUserControl` | static SSR |

Routes are the legacy URLs: `/Modules/Sales/<folder>/<Name>.mix`.

### Widgets (5, no `@page`, static SSR)
`CurrentOfficeSalesByMonthWidget`, `SalesByGeographyWidget`, `SalesByOfficeWidget`, `TopSellingProductOfAllTimeCurrentWidget`,
`TopSellingProductOfAllTimeWidget` — derive from `MixERPWidget`, `[WidgetSource("/Modules/Sales/Widgets/<Name>.ascx")]`
(matches `core.widgets.widget_source`). Hidden GridView tables are rendered by `Widgets/HiddenGridViewTable.razor` with the same
ids/headers/raw values that `prepareChart`/`preparePieChart` parse; SalesByGeography keeps `MixERPGridView`.
`CurrentOfficeSalesByMonthWidget.AccessLevel` override (PolicyBased) kept.

## Kept quirks (intentional, original behaviour)
* `Quotation.Save` splits `transactionIds` with `Conversion.TryCastInteger` (others use `TryCastLong`).
* `TransactionPosting.Save` checks `bankInstrumentCode` twice.
* `Confirmation/Receipt` checklist `OverridePath` is `/Modules/Sales/DirectSales.mix`; Receipt/Return confirmation paths keep `~/`.
* Report pages pass the parameter collection twice (original called `AddParameterToCollection` twice);
  DirectSalesInvoiceReport and SalesReturnReport add the same pair twice to the list.
* `Entry/Return.mix` without a valid `TranId` (`<= 0`) forces navigation to `/Modules/Sales/Return.mix` and renders nothing.

## Parity
* **Routes/endpoints:** 38 pages + 5 widgets (= 43 original `.ascx`), 15 ASMX methods, 7 static scripts.
  The menu URL `~/Modules/Sales/Index.mix` (core.menus) had no `.ascx` in the original; the host `/Modules/{*path}` catch-all
  renders the empty container exactly as before — nothing to create.
* **Background jobs / startup tasks / cache invalidation:** none in the original (no timers, hosted work or cache writes).
* **Auth:** `[Authorize]` on all 38 routes and `.RequireAuthorization()` on all 15 endpoints (Modules/web.config denied anonymous);
  `ITransaction` on the 6 Entry pages; `RestrictedTransactionMode = IsRestrictedMode` on the 6 Confirmation pages; service guards
  (`Stores.IsSalesAllowed`, Return `IsValidStockTransaction`/`IsValidParty`, receipt-mode guards) unchanged.
* **Localization:** every `Titles.*` / `Warnings.*` key used by the originals is still referenced; client validators keep
  `Resources.Warnings.*` (CompareAmountErrorMessage, DateErrorMessage ×2, DueFrequencyErrorMessage, LateFeeErrorMessage,
  ItemErrorMessage, RecurringAmountErrorMessage).

## Host wiring (final solution step — NOT done by this module step)
1. `MixERP.Net.FrontEnd.csproj` (MODULE WIRING POINT): `<ProjectReference Include="Modules\Sales\MixERP.Net.Core.Modules.Sales.csproj" />`.
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies` += `typeof(MixERP.Net.Core.Modules.Sales.Delivery).Assembly`
   (drives Router `AdditionalAssemblies`, `MapRazorComponents().AddAdditionalAssemblies(...)` and `WidgetRegistry`).
3. `Program.cs`: `app.MapSalesEndpoints();` (or the alias `app.MapSalesServices();`).
4. No services to register — there is no `AddSalesServices` (all data access is static; session/ClientPageRegistry are host-registered).
5. The StockTransactionForm/PartyControl components on the Entry pages call `ItemData.asmx`, `PartyData.asmx`
   (Inventory), `Finance/Services/AccountData.asmx` and `BackOffice/Services/TaxData.asmx`; those come from the
   Inventory, Finance and BackOffice modules' endpoint maps. TopSellingItems uses the host's `getDocHeight()` script.
