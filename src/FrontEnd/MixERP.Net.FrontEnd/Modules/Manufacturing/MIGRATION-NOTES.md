# MixERP.Net.Core.Modules.Manufacturing — migration notes

.NET Framework 4.5.1 WebForms module (2 `.ascx` user controls, no services) →
Blazor Server Razor class library (`Microsoft.NET.Sdk.Razor`, `net10.0-windows`, `EnableWindowsTargeting=true`).
The module references `MixERP.Net.FrontEnd.Shared` (not the host) and follows the MODULE CONTRACT in
`FrontEnd/MixERP.Net.FrontEnd/MIGRATION-NOTES.md`.

## Route table

Both pages inherit `MixERPUserControl` and carry `@attribute [Authorize]` (replaces the `Modules/web.config`
deny-anonymous rule).

| Route | Component | Base | Render mode | Layout |
|---|---|---|---|---|
| `/Modules/Manufacturing/Index.mix` | `Manufacturing.Index` | MixERPUserControl | static SSR | BackendMaster (default) |
| `/Modules/Manufacturing/Setup/WorkCentes.mix` | `Manufacturing.Setup.WorkCentes` | MixERPUserControl | static SSR | BackendMaster (default) |

Kept quirks:
* The original misspelling `WorkCentes` is kept in the class name and URL.
* Both originals had only the `<%@ Control %>` directive (no markup) and an empty `OnControlLoad`. The components keep
  the empty `OnControlLoad` override and render the empty `<div class="container">` of the Modules/Default.aspx host
  the control was loaded into (same as Purchase `Index.razor`). The base `Initialize()` still runs
  OnControlLoad → CheckAccessLevel → CheckTransactionPostingStatus; `AccessLevel` is not overridden (PolicyBased).

## Parity checks

* Endpoints / handlers / hubs: none (no `.asmx`, `.ashx`, `Services/*.cs`). No `MapManufacturingServices` extension
  is exposed because it would be empty.
* Background jobs / startup tasks / cache invalidation: none.
* Localization: none (no resources, no `Titles.*` use).
* AuthZ: `[Authorize]` on both pages + inherited base-class checks (login, culture, force-logoff, access level).

## Host wiring (final wiring step — the host is NOT edited by this module step)

1. `MixERP.Net.FrontEnd.csproj` MODULE WIRING POINT:
   `<ProjectReference Include="Modules\Manufacturing\MixERP.Net.Core.Modules.Manufacturing.csproj" />`.
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies`:
   `typeof(MixERP.Net.Core.Modules.Manufacturing.Index).Assembly` (drives Router `AdditionalAssemblies` and
   `MapRazorComponents().AddAdditionalAssemblies(...)`). No `ModuleRegistry.Map` entries are needed (every page has `@page`).
3. Program.cs MODULE WIRING POINT (endpoints): nothing — the module has no endpoints.
4. Program.cs MODULE WIRING POINT (services): nothing — the module registers no services.

## Deleted files

* `Index.ascx` / `.ascx.cs` / `.ascx.designer.cs` → `Index.razor`.
* `Setup/WorkCentes.ascx` / `.ascx.cs` / `.ascx.designer.cs` → `Setup/WorkCentes.razor`.
* `Properties/AssemblyInfo.cs` → csproj assembly metadata (Title/Product, Company, Copyright, NeutralLanguage, versions,
  CLSCompliant(true), ComVisible(false), Guid).
* `packages.config` → `PackageReference Serilog 4.4.1`.
* `Web.config`, `Web.Debug.config`, `Web.Release.config`: only `compilation`/`httpRuntime` and System.Web.Razor/WebPages
  binding redirects — no appSettings, no connection strings, nothing to move to appsettings.
* `Services/web.config`: `customErrors mode="Off"`; the module has no services, so nothing to port.

Kept as `None` items: `Package.xml`, `SQL/Menu.sql`, `SQL/Module.sql`, `Mix Open Foundation.snk` (signing key).
