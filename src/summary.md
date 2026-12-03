# MixERP .NET Framework 4.5 / 4.5.1 → .NET 10 upgrade (iteration 7)

## Outcome

- `dotnet build MixERP.Net.sln -c Release`: **0 errors, 0 warnings** (53 projects).
- `dotnet build Utilities/MixERP.Net.Utility.Deployment/MixERP.Net.Utility.Deployment.csproj -c Release` (not in the solution): **0 errors, 0 warnings**.
- `dotnet list package --vulnerable --include-transitive`: no vulnerable packages in any project.
- `dotnet test MixERP.Net.sln`: the solution has no test projects, so no tests ran.

## Approach

This iteration started from the baseline commit `bb756c50` with a partial, automatic project-file conversion: 9 projects were still in the old format, 14 libraries targeted only `netstandard2.0`, and no source code had been migrated.

The branch `main-upgrade-itr-5` already holds a complete migration of the same source commit. It uses the target layout this iteration asks for: libraries on `net10.0;netstandard2.0` and applications on single-TFM `net10.0`. Iteration 5 recommended restoring it instead of repeating the work, so the `src/` tree was restored from that branch. It was then rebuilt, re-scanned for advisories and cleaned of warnings. Iteration 6 (`main-upgrade-itr-6`) used a different design, a Web Forms → Blazor rewrite, and its parity check recorded 20 regressions. It was not used, because the iteration 5 design keeps the existing pages, `Global.asax` and `Web.config` running unchanged.

What the restored migration contains, in brief:

- **Project system:** all 54 `.csproj` files are SDK-style. `packages.config` files and the `packages/` folder are removed. Shared settings live in `Directory.Build.props`, and the System.Web package wiring lives in `Directory.Build.targets` (opt-in per project with `<UseSystemWeb>true</UseSystemWeb>`).
- **Hosting:** before the upgrade, IIS hosted the site. `Global.asax.Application_Start` set up logging, checked for updates, registered the extensionless routes (`Routes.RegisterRoutes`), created the global login table and installed the reports. OWIN `Hubs/Startup` mapped the SignalR 2 hubs. Now a new `Program.cs` runs the unchanged Web Forms application on **WebFormsForCore 1.6.8**, a port of System.Web to ASP.NET Core, so `Global.asax` still runs the same start-up steps. `Program.cs` also maps the SignalR hubs with ASP.NET Core SignalR, and `Scripts/mixerp/signalr-hubs.js` keeps the `$.connection.*` API the page scripts call.
- **Security:** `FormsTicketAuthenticationHandler` lets the hubs read the Forms sign-in cookie. `RequestFiltering` blocks `.config`, `.cs`, `bin/` and similar paths, which IIS used to block. `Microsoft.AspNetCore.WebUtilities` is pinned to 2.3.14 (GHSA-6527-9fp8-r4x6), and `System.Security.Cryptography.Pkcs` and `.Xml` are pinned to 10.0.14.
- **Libraries:** Npgsql 2.2 → 10.0.3 (8.0.9 on the `netstandard2.0` leg); PetaPoco uses `NpgsqlFactory.Instance`; Serilog 1.5 → 4.4; MarkdownDeep → Markdig; `WebClient` → `HttpClient`; System.Drawing → SkiaSharp; `SHA512CryptoServiceProvider` → `SHA512.Create()` (same hash).

### Changes made in this iteration

- `FrontEnd/MixERP.Net.FrontEnd/Base/MixERPWebpage.cs`: suppressed CS0649 on the `menus` field with a local `#pragma` and a comment. The field was never assigned in the original code either, and only the unused private `VerifyAccess`/`GetMenu` methods read it. Behaviour is unchanged.

## Target frameworks

- **`net10.0;netstandard2.0`:** the Logic libraries (Framework, i18n, Common, DBFactory, PetaPoco, ApplicationState, Entities, HtmlParser, Messaging.Email, TransactionGovernor(.Data), Updater), the `*.Data` projects, both CurrencyConversion plug-ins and FirstSteps.
- **`net10.0` only (libraries):** the 11 server-control projects under `Libraries/Server Controls/Project`, ReportManager and the 8 `Modules/*` projects. The reasons are listed under Next steps.
- **Applications:** FrontEnd (`Microsoft.NET.Sdk.Web`, `net10.0`), SqlBundler (`net10.0` console), Deployment (`net10.0-windows` WinForms).

## Next steps

- **Single-TFM libraries (no `netstandard2.0` leg).** The pre-upgrade script had multi-targeted these 11 server-control projects: AttachmentFactory, Common, Flag, PartyControl, ReportEngine, ScrudFactory, StockAdjustmentFactory, StockTransactionFactory, StockTransactionViewFactory, TransactionChecklist and TransactionViewFactory. They now target `net10.0` only.
  - Every one of them is a Web Forms control library (`CompositeControl`/`System.Web.UI`), and many controls are split across partial-class files.
  - Their System.Web comes from `WebFormsForCore.Web`, which ships only `net8.0`/`net10.0` assets and declares a `FrameworkReference` to `Microsoft.AspNetCore.App`. That puts them under the KB 01 Step 4 exception for projects that reference the ASP.NET Core shared framework.
  - `System.Web.UI` has no `netstandard2.0` surface (SystemWebAdapters does not provide it), so the `netstandard2.0` leg would have to compile an assembly with no controls in it.
  - All of their consumers (FrontEnd, the modules, ReportManager) are on `net10.0`, so no .NET Framework caller needs them.
  - If a .NET Framework consumer has to keep using them during a side-by-side migration, add a `net451`/`net48` bridge leg per KB 30 instead.
- **ReportManager: `netstandard2.0` removed under the NU1201 rule.** It references `MixERP.Net.WebControls.ReportEngine`, which is `net10.0` only (see above). Revisit if ReportEngine ever gains a `netstandard2.0` leg.
- **Runtime not verified.** The application was not started, by design. Smoke-test the following against a real PostgreSQL database:
  - sign-in, sign-out and session timeout;
  - the extensionless routes and the ASMX/JSON services;
  - the SignalR features: end-of-day operation, database backup and the update installer;
  - attachment upload and `ImageHandler.ashx` thumbnails (SkiaSharp);
  - sales and purchase postings and the stock adjustment Dr/Cr check;
  - date-heavy screens (Npgsql 6+ is stricter about `timestamp` and `timestamptz`).
- **Tests:** there are no test projects. Add an xUnit project for PetaPoco, DbOperation, ScrudFactory and ImageHelper, and run `dotnet build -c Release` in CI.
- **`MixERP.Net.Utility.Deployment`** is not in `MixERP.Net.sln` and has its own `.sln`. Build it separately in CI or add it to the solution. Its IIS setup should move to Kestrel behind a reverse proxy, or to a container.
- **Dead code:** the `MixERPWebpage.menus` field and the `VerifyAccess`/`GetMenu` methods. Removing or wiring them up is a product decision.
- **Leftover NuGet artifacts:** the `.nuget` folder (`NuGet.targets` and a `packages.config` listing `xunit.runners 1.9.2`) is unused by the SDK-style build and can be deleted.
- **Parallel build note:** a parallel build can print a transient MSB3026 copy-retry warning when module projects copy their output into `FrontEnd/MixERP.Net.FrontEnd/bin` while the host is building. The retry succeeds, and a clean rebuild showed 0 warnings.
- **Configuration and secrets:** keep the DB password, SMTP credentials and currency API keys out of source control (environment variables or a secrets store). Add an explicit `<machineKey>` if the hubs cannot decrypt the sign-in cookie across instances. In production, change `SslMode.Prefer` to `VerifyFull` and narrow `AllowedHosts`.
- **Linux:** `SkiaSharp.NativeAssets.Linux` needs `libfontconfig1`. Use the `NoDependencies` variant in minimal containers.
