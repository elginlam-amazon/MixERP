# MixERP.Net.Entities — Migration Notes (.NET Framework 4.5.1 → net10.0)

## Project file
- Converted to SDK-style `Microsoft.NET.Sdk`, `net10.0`. `Properties/AssemblyInfo.cs` is kept
  (`GenerateAssemblyInfo=false`); strong-name signing with `Mix Open Foundation.snk` is kept.
- `packages.config` removed; `Npgsql` 2.2.3 → `Npgsql` 11.0.0 PackageReference (same version as
  PetaPoco / Common / i18n).
- Removed references (none were used by code in this project):
  - `Mono.Security` (bundled with Npgsql 2.x only)
  - `Serilog` 1.4.155 (stale HintPath, unused; never in packages.config)
  - `System.Web`, `System.Configuration`, `System.Runtime.Caching` (unused)
  - `System`, `System.Core`, `System.Data`, `System.Xml`, `System.Xml.Linq`,
    `System.Data.DataSetExtensions`, `Microsoft.CSharp` (implicit in net10.0)
- ProjectReference path `..\MixERP.net.Common\` fixed to `..\MixERP.Net.Common\` (case-sensitive filesystems).

## Code
- `Transactions.cs`: removed the unused `using System.Web;`. Also removed from
  `Templates/Generator.template` so T4 regeneration does not reintroduce it.

## App.config (retired)
- `system.data/DbProviderFactories` Npgsql registration → handled by the migrated PetaPoco
  (`PetaPocoConfiguration.EnsureProviderFactoriesRegistered()`).
- Serilog `bindingRedirect` → not applicable on modern .NET (no binding redirects).

## Runtime requirement
- `PetaPocoDB()` calls `base("")`, which uses the first entry under `ConnectionStrings` in the
  `IConfiguration` passed by the host to `PetaPocoConfiguration.Configure(...)`. The host must
  supply `ConnectionStrings`.

## T4 templates (design-time only)
- `*.tt`, `Processors/*.processor.template`, `Templates/Generator.template` are Visual Studio
  design-time generators (EnvDTE, System.Windows.Forms, ConfigurationManager, and a built
  FrontEnd `bin\Npgsql.dll`). They require the VS .NET Framework T4 host to regenerate and are
  not part of the net10.0 build. Generator metadata is preserved in the .csproj.

## Security item (action for user)
- `Processors/*.processor.template` hard-code a developer PostgreSQL connection string including
  a password. It is design-time only, but should be moved out of source control
  (environment variable / user secrets) and the credential rotated.
