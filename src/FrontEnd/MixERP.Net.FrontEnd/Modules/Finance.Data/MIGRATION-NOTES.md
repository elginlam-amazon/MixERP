# MixERP.Net.Core.Modules.Finance.Data — Migration Notes

Migrated from .NET Framework 4.5.1 to net10.0 (SDK-style project).

## Changes
- Project converted to SDK-style `Microsoft.NET.Sdk`, `net10.0`. Assembly name, root namespace,
  strong-name key (`Mix Open Foundation.snk`), NoWarn 1685 and code-analysis ruleset preserved.
- `Properties/AssemblyInfo.cs` attributes moved into the .csproj (Title, Company, Product, Copyright,
  NeutralResourcesLanguage `en`, CLSCompliant(true), ComVisible(false), Guid 8aa3e45a-19d6-4c1c-a943-2675d02f624c,
  AssemblyVersion/FileVersion 1.2.0.1, InformationalVersion "1.2.0.1 RC").
- Packages: Npgsql 2.2.3 (+ bundled Mono.Security) → Npgsql 11.0.0; Serilog 1.5.7 + Serilog.FullNetFx → Serilog 4.4.1.
- `packages.config` and `app.config` (Serilog binding redirect only) removed — not needed on modern .NET.
- ProjectReference paths fixed to match on-disk casing (`MixERP.Net.Common`, `MixERP.Net.DBFactory.csproj`) for Linux builds.
- `EODOperation.Listen`: the notice is now Npgsql 11 `PostgresNotice` (via migrated DbFactory `DbNotificationArgs.Notice`);
  `Notice.Message` → `Notice.MessageText` (same server message field). Severity check and Detail mapping unchanged.
- All other source files compile unchanged against Npgsql 11 / Serilog 4 (transaction/rollback flows and log templates untouched).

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

## Date-typed function arguments (Npgsql 11 typed parameters)
Npgsql 2.2 inlined parameter values as untyped literals; Npgsql 11 sends a .NET `DateTime` as a typed
`timestamp`/`timestamptz` parameter, which PostgreSQL will not implicitly convert to `date` during function
overload resolution. The legacy-timestamp switch does NOT cover this. In `Helpers/Transaction.cs` (`Add`),
the calls `transactions.get_new_transaction_counter(@ValueDate::date)` and
`transactions.get_transaction_code(@ValueDate::date, @OfficeId::integer, @UserId::integer, @LoginId::bigint)`
now cast explicitly to match the function signatures. All other date arguments in this library already used `::date`.
