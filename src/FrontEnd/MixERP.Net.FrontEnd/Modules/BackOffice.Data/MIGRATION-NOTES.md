# MixERP.Net.Core.Modules.BackOffice.Data — Migration Notes

Migrated from .NET Framework 4.5.1 to net10.0 (SDK-style project).

## Changes
- Project converted to SDK-style `Microsoft.NET.Sdk`, `net10.0`. Assembly name, root namespace,
  strong-name key (`Mix Open Foundation.snk`), NoWarn 1685 and code-analysis ruleset preserved.
- `Properties/AssemblyInfo.cs` attributes moved into the .csproj (Title, Company, Product, Copyright,
  NeutralResourcesLanguage `en`, CLSCompliant(true), ComVisible(false), Guid 794bfceb-d3b2-4b08-a331-0bd509493ea2,
  AssemblyVersion/FileVersion 1.2.0.1, InformationalVersion "1.2.0.1 RC").
- Packages: Npgsql 2.2.3 (+ bundled Mono.Security) → Npgsql 11.0.0; Serilog 1.5.7 + Serilog.FullNetFx → Serilog 4.4.1.
- `packages.config` and `app.config` (Serilog binding redirect only) removed — not needed on modern .NET.
- ProjectReference paths fixed to match on-disk casing (`MixERP.Net.Common`, `MixERP.Net.DBFactory.csproj`) for Linux builds.
- No source (.cs) code changes were required; all 12 source files compile unchanged against Npgsql 11 / Serilog 4.

## Host requirements (Npgsql 6+ behavior)
Npgsql 6+ changed `timestamp`/`timestamptz` ↔ `DateTime.Kind` mapping. No conversion code was changed here.
The host application must, at startup:
```csharp
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance);
```

## Parity enumeration
N/A — library. No routes/endpoints, background jobs, auth rules or own localization resources
(consumes MixERP.Net.i18n.Resources only).
