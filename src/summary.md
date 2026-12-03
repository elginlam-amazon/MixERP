# .NET Framework 4.5/4.5.1 → net10.0 migration: completion cycle summary

## State found
AWS Transform Custom (atx) had already converted all 54 in-scope projects to SDK-style `net10.0` or `net10.0-windows`, plus the new `MixERP.Net.FrontEnd.Shared` RCL. It then reported FAILURE at a late bookkeeping step. `dotnet build MixERP.Net.sln` already succeeded with **0 errors and 41 warnings**. No project references `System.Web.UI/Mvc/Http`, `System.Data.Entity`, `packages.config` or `PreApplicationStartMethod`. `System.Web.HttpUtility` is still used, and it is part of .NET 10. No `Global.asax` remains.

## Changes in this cycle (warning cleanup; no behaviour change)
- **PetaPoco**: added `[assembly: System.CLSCompliant(true)]`. The library's public surface is CLS-clean, so the `PetaPocoDB : Database` CS3009 warning is gone and the `Record<T>` `Sql` overloads are fine.
- **CLS-compliance on members that expose Npgsql 11 or ASP.NET Core types** (neither library is CLS-annotated). I followed the existing per-member `[CLSCompliant(false)]` convention:
  - DbFactory: `DbNotificationArgs.Notice`, `DbOperation.ListenNonQuery`
  - BackOffice.Data: `QueryTool.GetDataTable`
  - Inventory/Purchase/Sales.Data: the `IEnumerable<NpgsqlParameter>` helpers
  - Framework: `MixERPPlaceHolder`, `MixERPUserControlBase`, `MixERPWebPageBase`, `MixERPWidget`, `PlaceHolderRegistry`, `HttpContextProvider`, `MixERPException.Handle/GetFromSession`
- **Razor `_Imports` CS3008**: Sales, Purchase, CRM, POS and Manufacturing already set `@attribute [CLSCompliant(false)]` once in `_Imports.razor`. I applied that pattern to `MixERP.Net.FrontEnd.Shared`, BackOffice, Finance and Inventory as well, and removed the duplicates that pattern makes redundant:
  - the per-page lines in those three modules
  - `Shared/Layouts/_Imports.razor`
  - the attribute on the `.cs` halves of the partial `AccountStatementBase`, `RetainedEarningsBase` and `TransferRequestListBase`
- **MixERPWebpage.menus (CS0649)**: the field is never assigned. That was also true in the legacy page, and its only readers (`VerifyAccess`, `GetMenu`) are never called. I suppressed the warning locally with a comment.
- **Utility.Deployment SYSLIB0004**: removed `RuntimeHelpers.PrepareConstrainedRegions()`. Constrained execution regions do nothing on .NET Core, and the try/finally cleanup is unchanged.

## Verification
- `dotnet build src/MixERP.Net.sln --no-incremental`: 0 errors, 0 warnings.
- `dotnet build src/Utilities/MixERP.Net.Utility.Deployment/...csproj` (this project is not in the solution, as before): 0 errors, 0 warnings.
- `dotnet list package --vulnerable --include-transitive`: no vulnerable packages reported.
- The solution has no test projects, so there were no unit tests to run.

## Next steps
- `MixERP.Net.Utility.Deployment` (WinForms installer) was never part of `MixERP.Net.sln`, before or after the upgrade, so solution builds do not cover it. Decide whether to add it.
- The `.nuget` solution folder (`NuGet.targets`, `packages.config` with `xunit.runners 1.9.2`) is a legacy NuGet-restore artifact. No SDK project imports it. It can be removed once the team confirms nothing external uses it.
- `MixERPWebpage.VerifyAccess` and `GetMenu` are dead code carried over from the legacy page. Consider deleting them along with the `menus` field.
- The remaining functional-review items from the atx run (Web Forms → Blazor parity, `.asmx` → minimal-API endpoints, SignalR Core hubs) are listed in the atx `nextsteps.md` artifact and need manual and runtime verification. Per the run rules, the application was not started.
