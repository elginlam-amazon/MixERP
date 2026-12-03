# MixERP.Net.Core.Modules.POS — migration notes

.NET Framework 4.5.1 WebForms module (2 `.ascx` user controls, no services/handlers/widgets/hubs) →
Blazor Server Razor class library (`Microsoft.NET.Sdk.Razor`, `net10.0-windows`, `EnableWindowsTargeting=true`).
The module references `MixERP.Net.FrontEnd.Shared` (not the host) and follows the MODULE CONTRACT in
`FrontEnd/MixERP.Net.FrontEnd/MIGRATION-NOTES.md`.

## Route table

Both pages inherit `MixERPUserControl` and carry `@attribute [Authorize]` (replaces the `Modules/web.config`
deny-anonymous rule). The base runs the page checks and `Initialize()` (OnControlLoad → CheckAccessLevel →
CheckTransactionPostingStatus) exactly as the WebForms base did.

| Route | Component | Original | Base | Render mode | Layout |
|---|---|---|---|---|---|
| `/Modules/POS/Index.mix` | `MixERP.Net.Core.Modules.POS.Index` | `Index.ascx` (no markup, empty `OnControlLoad`) | MixERPUserControl | static SSR | BackendMaster |
| `/Modules/POS/AssignCashier.mix` | `MixERP.Net.Core.Modules.POS.AssignCashier` | `AssignCashier.ascx` (empty `ScrudPlaceholder`, empty `OnControlLoad`) | MixERPUserControl | static SSR | BackendMaster |

Both components render the empty `<div class="container">` of the `Modules/Default.aspx` host, which was the only
body content of the original responses (an empty `asp:PlaceHolder` renders nothing; the original
`AssignCashier.OnControlLoad` never added a Scrud to it).

## Endpoints / services

None. The module had no `.asmx`/`.ashx` (the `Services/` folder only held a `web.config`), so there is no
`MapPOSServices` / `AddPOSServices` extension.

## Host wiring (final wiring step — the host is NOT edited by this module step)

1. `MixERP.Net.FrontEnd.csproj` MODULE WIRING POINT:
   `<ProjectReference Include="Modules\POS\MixERP.Net.Core.Modules.POS.csproj" />`.
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies`:
   `typeof(MixERP.Net.Core.Modules.POS.Index).Assembly` (drives Router `AdditionalAssemblies`,
   `MapRazorComponents().AddAdditionalAssemblies(...)` and `WidgetRegistry.RegisterAssemblies(...)`).
   No `ModuleRegistry.Map` entries are needed (both pages have `@page`).
3. Program.cs: nothing (no endpoints, no services, no hubs).

## File disposition

| File | Disposition |
|---|---|
| `Index.ascx` (+ `.cs`, `.designer.cs`) | → `Index.razor`, originals deleted |
| `AssignCashier.ascx` (+ `.cs`, `.designer.cs`) | → `AssignCashier.razor`, originals deleted |
| `Properties/AssemblyInfo.cs` | → csproj properties + `AssemblyAttribute` items (CLSCompliant(true), ComVisible(false), Guid), deleted |
| `packages.config` (Serilog 1.5.7) | → `PackageReference Serilog 4.4.1` (Serilog.FullNetFx dropped: .NET Framework-only), deleted |
| `Web.config`, `Web.Debug.config`, `Web.Release.config` | only `compilation`/`httpRuntime` and System.Web.Razor/WebPages binding redirects — nothing to move to appsettings; deleted |
| `Services/web.config` | `customErrors mode="Off"` only (host owns error handling); deleted with the empty `Services/` folder |
| `Package.xml`, `SQL/Menu.sql`, `SQL/Module.sql`, `Mix Open Foundation.snk` | kept unchanged (`None` items; assembly still strong-name signed) |

ProjectReference fix: the legacy `Libraries\Logic\MixERP.net.Common` path does not exist on case-sensitive file
systems; it now points to `Libraries\Logic\MixERP.Net.Common\MixERP.Net.Common.csproj`.
