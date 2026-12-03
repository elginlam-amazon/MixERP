# MixERP.Net.Core.Modules.CRM — migration notes

.NET Framework 4.5.1 WebForms module (9 `.ascx` user controls) → Blazor Server Razor class library
(`Microsoft.NET.Sdk.Razor`, `net10.0-windows`, `EnableWindowsTargeting=true`).
The module references `MixERP.Net.FrontEnd.Shared` (not the host) and follows the MODULE CONTRACT in
`FrontEnd/MixERP.Net.FrontEnd/MIGRATION-NOTES.md`.

Control count: the module contains exactly 9 `.ascx` files (the migration request mentioned 10 but listed 9 names; no
10th control exists in the baseline). There are no `.asmx`, `.ashx`, `.master`, widgets, hubs, reports, scripts or
`.resx` files. `SQL/Menu.sql` and `SQL/Module.sql` are empty in the baseline.

## Route table

All pages inherit `MixERPUserControl` (namespace kept from the original `Inherits=`) and carry `@attribute [Authorize]`
(replaces the `Modules/web.config` deny-anonymous rule). None overrides `AccessLevel` (PolicyBased) or sets
`MasterPageId`/`OverridePath`/`IsLandingPage`, so the Router default layout `BackendMaster` applies.

| Route | Component | Render mode | Logic |
|---|---|---|---|
| `/Modules/CRM/Index.mix` | `CRM.Index` | static SSR | empty `OnControlLoad`, host container div |
| `/Modules/CRM/Lead.mix` | `CRM.Lead` | static SSR | empty `OnControlLoad`, host container div |
| `/Modules/CRM/LeadFollowup.mix` | `CRM.LeadFollowup` | static SSR | empty `OnControlLoad`, host container div |
| `/Modules/CRM/Opportunity.mix` | `CRM.Opportunity` | static SSR | empty `OnControlLoad`, host container div |
| `/Modules/CRM/OpportunityFollowup.mix` | `CRM.OpportunityFollowup` | static SSR | empty `OnControlLoad`, host container div |
| `/Modules/CRM/ConvertLeadToOpportunity.mix` | `CRM.ConvertLeadToOpportunity` | static SSR | empty `OnControlLoad`, host container div |
| `/Modules/CRM/Setup/LeadSources.mix` | `CRM.Setup.LeadSources` | InteractiveServer | Scrud `lead_source_id`, `crm.lead_sources`, `Titles.LeadSources` |
| `/Modules/CRM/Setup/LeadStatuses.mix` | `CRM.Setup.LeadStatuses` | InteractiveServer | Scrud `lead_status_id`, `crm.lead_statuses`, `Titles.LeadStatuses` |
| `/Modules/CRM/Setup/OpportunityStages.mix` | `CRM.Setup.OpportunityStages` | InteractiveServer | Scrud `opportunity_stage_id`, `crm.opportunity_stages`, `Titles.OpportunityStages` |

The Scrud pages replace `ScrudPlaceholder` + `new Scrud { ... }` + `Controls.Add` with a `<Scrud ... />` component whose
parameters are set in `OnControlLoad` (Sales/Setup pattern). The `using (Scrud ...)` dispose is owned by the component
lifecycle now.

## Endpoints / services / static assets

None. The legacy `Services/` folder held only a `web.config` (`customErrors mode="Off"`), so there is no
`MapCRMServices` extension and no `AddCRMServices`. No `wwwroot`.

## Deleted legacy files

* `*.ascx`, `*.ascx.cs`, `*.ascx.designer.cs` (9 each) — replaced by the `.razor` components above.
* `Web.config`, `Web.Debug.config`, `Web.Release.config` — only `compilation`/`httpRuntime` and System.Web.Razor binding
  redirects; no appSettings/connectionStrings to move.
* `Services/web.config` — `customErrors Off` only.
* `packages.config` — `Serilog` 1.5.7 → `PackageReference Serilog 4.4.1` (host/module version). `Serilog.FullNetFx`
  (a HintPath reference) is dropped: no modern equivalent, and no API of it was used.
* `Properties/AssemblyInfo.cs` — metadata moved into csproj properties / `AssemblyAttribute` items
  (CLSCompliant(true), ComVisible(false), Guid `252931b3-b4b5-4b26-a09f-99de54eecc14`, version 1.2.0.1 / 1.2.0.1 RC).

## Host wiring (final wiring step — the host is NOT edited by this module step)

1. `MixERP.Net.FrontEnd.csproj` MODULE WIRING POINT:
   `<ProjectReference Include="Modules\CRM\MixERP.Net.Core.Modules.CRM.csproj" />`.
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies`:
   `typeof(MixERP.Net.Core.Modules.CRM.Index).Assembly` (drives Router `AdditionalAssemblies` and
   `MapRazorComponents().AddAdditionalAssemblies(...)`). No `ModuleRegistry.Map` entries are needed (every page has `@page`).
3. Program.cs MODULE WIRING POINT (services): nothing.
4. Program.cs MODULE WIRING POINT (endpoints): nothing.
