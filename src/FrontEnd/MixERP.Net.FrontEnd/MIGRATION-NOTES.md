# MixERP.Net.FrontEnd — migration notes (WebForms .NET Framework 4.5.1 → Blazor Server net10.0-windows)

> This file is written in stages. The section below covers the host project, startup, auth, config, SignalR and static
> assets (checklist tasks 20–65). The page/layout/service sections, the route table, the module contract and the
> gate results are added by the later steps (tasks 66–108).

## Host project (tasks 20–24)

* SDK-style `Microsoft.NET.Sdk.Web`, `net10.0-windows` + `EnableWindowsTargeting=true` (the TransactionChecklist →
  HtmlParser closure is Windows-only; **the Windows Desktop runtime is required at run time**). `GenerateAssemblyInfo=false`:
  `Properties/AssemblyInfo.cs` is kept (incl. `AssemblyInformationalVersion("1.2.0.1 RC")`) and now also declares
  `[assembly: SupportedOSPlatform("windows")]`.
* `packages.config` removed. Package mapping: SignalR 2 / OWIN / Owin.Security → ASP.NET Core shared framework;
  `Microsoft.AspNet.SignalR.JS` → `@microsoft/signalr` 10.0.0 (`libman.json`, files committed under
  `wwwroot/lib/microsoft-signalr/`, no build-time restore needed); jQuery 1.6.4 → the files already shipped in
  `wwwroot/scripts` (not upgraded); Newtonsoft.Json 6.0.4 → 13.0.4; Serilog 1.5.7 → 4.4.1 (+ Serilog.Sinks.File 7.0.0,
  Serilog.AspNetCore 10.0.0); Npgsql 11.0.0 added (provider factory registration). The SignalR 2 jQuery client files
  (`wwwroot/scripts/jquery.signalR*.js`) are left in place as vendor files; nothing in the host loads them after the
  masters are converted (signalr-hubs.js façade).
* ProjectReferences use on-disk casing (`MixERP.Net.Common/MixERP.Net.Common.csproj`, `MixER.Net.StateServer/...`).
  New: Shared RCL, FirstSteps, CurrencyConversion.Currencylayer/OpenExchangeRates, StockTransactionViewFactory, DbFactory.
  **No module project is referenced** (MODULE WIRING POINT in the csproj, Program.cs and `Components/ModuleRegistry.cs`).
* `<DefaultItemExcludes>$(DefaultItemExcludes);Modules/**;Tests/**</DefaultItemExcludes>` — the module projects and the
  QUnit harness are not part of the host. `Tests/` HTML references `/Scripts/...`, which resolves through the legacy
  asset rewrite if the harness is ever served.
* Content-root data published (`CopyToPublishDirectory=PreserveNewest`), never web-served from wwwroot: `Resource/**`,
  `db/**`, `Backups/**`, `MixERP.Installation.config`, `License.txt`. `Designs/*.psd` are not published.
* `Properties/PublishProfiles/MixERPPublish.pubxml` kept as an SDK FileSystem profile with the same settings (Release,
  `C:\mixerp-published`, delete existing files, no symbols). Its legacy WPP targets (copy `Modules\**` and module dlls
  into `bin\`, `CleanBinDirectory`, `CustomFolderDeploy`) were dropped: modules become referenced RCLs.
* `Properties/launchSettings.json`: https://localhost:44301 (the former IIS Express SSL port) and http://localhost:2904.

## Startup (Program.cs) — Global.asax / OWIN Startup replacement (tasks 25–37)

Application_Start, in the original order:

| Legacy | New |
|---|---|
| `LogManager.IntializeLogger()` | `Application/LogManager.cs` (Serilog 4 `WriteTo.File(..., RollingInterval.Day)`, same `<dir>/<short date with / → ->/log.txt` path, `MinimumLogLevel`/`ApplicationLogDirectory` from `config.mixerp`, catalog = `AppUsers.GetCurrent(0).Catalog` because no request exists at startup). Called before `builder.Build()` (only Common + PetaPoco configuration are needed), then `builder.Host.UseSerilog(Log.Logger)` routes framework logs into the same static logger. **Deliberate:** if the database is unreachable the logger falls back to `~/Resource/Temp` and the default (Verbose) level and logs the error, instead of failing host start (WebForms retried Application_Start on the next request; the sign-in page must still be able to redirect to `/site/offline.html`). |
| `UpdateManager.CheckForUpdates(Application)` | `UpdateCheckHostedService : BackgroundService` → `UpdateManager.CheckForUpdatesAsync(ApplicationStateBag)` (same body; sets `ApplicationStateBag.UpdateAvailable`). |
| `Routes.RegisterRoutes(RouteTable.Routes)` | `Application/Routes.cs` deleted; `"Registering routes."` is still logged. `""` → SignIn (`@page "/"`), `Reports/{path}` → ReportMaster (`@page "/Reports/{path}"`), `Modules/{*path}` → Modules/Default (`@page "/Modules/{*path}"`). |
| `GlobalLogin.CreateTable()` | Program.cs, synchronously after `PetaPocoConfiguration.Configure`. Wrapped in try/catch + `Log.Error` so an unreachable database does not stop the host (same reason as above). |
| `Repository.DownloadAndInstallReports()` | `ReportInstallerHostedService` awaits `Repository.DownloadAndInstallReportsAsync()` (try/catch + log). |
| `Application_Error` → `ApplicationError.Handle(Server.GetLastError())` | Inline middleware (after `UseSession`, so the exception can be stored in session) calls the ported `ApplicationError.Handle(ex, HttpContext)`: MixERPException (or inner MixERPException) → `MixERPException.Handle` (session + redirect to `~/Site/RuntimeError`); anything else is logged and rethrown to `UseDeveloperExceptionPage` (Development) / `UseExceptionHandler("/Site/Error")` (anonymous error endpoint, review fix LOW1). The `ThreadAbortException` branch was removed (no thread abort on .NET). |
| OWIN `app.MapSignalR()` | `app.MapHub<BaseHub>("/signalr/baseHub")`, `app.MapHub<UpdateHub>("/signalr/updateHub")`; `Hubs/Startup.cs` deleted. |

Static seams wired after `Build()`: `HttpContextProvider.Configure(CircuitAwareHttpContextAccessor)`,
`CacheFactory.Configure(IMemoryCache)`, `CommonConfiguration.Configure(config, contentRoot, PathBase)`,
`I18nConfiguration.Configure(config, contentRoot, IMemoryCache)`, `PetaPocoConfiguration.Configure`,
`UpdaterConfiguration.Configure`, `CurrencylayerHttp/OpenExchangeRatesHttp.Configure(IHttpClientFactory)` (named clients
registered), `ApplicationStateBag.Current`, `MixERPException.RuntimeErrorPath = "~/Site/RuntimeError"`,
`WidgetRegistry.RegisterAssemblies(ModuleRegistry.Assemblies)`, and the force-load of the reflection-discovered
assemblies (FirstSteps, both currency converters). `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)` and
`DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance)` (Web.config `<DbProviderFactories>`) run first.

Writable directories ensured at startup (created + write-probed via `FileSystemHelper.IsDirectoryWritable`):
`Resource/Static/Attachments`, `Resource/Temp/Images`, `Resource/CustomReports`, `Backups`.

Pipeline order: exception handling → (PathBase) → `LegacyAssetPathRewriteMiddleware` → `UseStaticFiles` (`.backup` →
`application/octet-stream`) → `UseRouting` → `UseRequestLocalization` (Accept-Language only, all cultures, default `en`
= `culture="auto"`) → `UseAuthentication` → `MixERPCultureMiddleware` (LoginView.Culture) → `UseAuthorization` →
authenticated `/Backups` and `/Resource/{Static,Temp}` branches → `UseSession` → ApplicationError middleware →
`UseAntiforgery` → endpoints (`MapStaticAssets`, `MapCommonEmbeddedScripts`, `MapI18nResources`,
`MapAttachmentFactoryEndpoints().RequireAuthorization()`, `MapStockTransactionViewEndpoints().RequireAuthorization()`,
hubs, MODULE WIRING POINT, `MapRazorComponents<App>().AddInteractiveServerRenderMode().AddAdditionalAssemblies(...)`).
The `MapFrontEndServices()` call for the 5 host asmx ports is made right after `MapReportHeaderEndpoint()` (task 97; pipeline: after `UseAuthorization`/`UseSession`).

* `ScriptResource.axd` handler and the `{resource}.axd` ignore route: **no replacement** (no ASP.NET AJAX/ScriptManager in
  Blazor). `WebResource.axd` → `MapCommonEmbeddedScripts()` (`/_mixerp/scripts/...`).
* Enhanced navigation/form handling is disabled (`Blazor.start({ ssr: { disableDomPreservation: true } })` in App.razor):
  the jQuery page scripts expect full page loads, as in WebForms.

## Authentication / session (tasks 26, 38–41)

* Forms auth → cookie auth: LoginPath `/SignIn.aspx`, `ReturnUrl`, 60 min sliding, HttpOnly, `SameAsRequest`,
  AccessDeniedPath `/Site/AccessIsDenied.aspx`. The sign-in ticket (Shared `MixERPWebpage.SetAuthenticationTicket`)
  keeps Name = global login id, IsPersistent = rememberMe, ExpiresUtc = now + 30 min (effective lifetime: see "Review
  fixes" LOW3). Data protection keys are persisted to `Resource/Keys` with application name `MixERP` (review fix LOW6);
  for multi-instance hosting put that directory on shared storage (or configure another shared key ring).
* InProc session (60 min, cookies) → `AddDistributedMemoryCache` + `AddSession` (IdleTimeout 60, HttpOnly, IsEssential).
* `Routes.razor` uses `AuthorizeRouteView` (NotAuthorized → `RedirectToLogin` → `/SignIn.aspx?ReturnUrl=`); static SSR
  requests are challenged by the cookie handler with the same redirect. Hubs are `[Authorize]`.
  `Modules/web.config` (deny `?`) → `Components/Pages/Modules/_Imports.razor` `@attribute [Authorize]`.
* Request context in circuits (design decision 3): `Infrastructure/CircuitAwareHttpContextAccessor.cs` is the
  `IHttpContextAccessor` given to `HttpContextProvider`. `Infrastructure/MixERPCircuitHandler.cs`
  (`CreateInboundActivityHandler`) installs, per circuit activity, an AsyncLocal synthetic `DefaultHttpContext`: User from
  `AuthenticationStateProvider`, `RequestServices` = circuit scope, Scheme/Host/PathBase/IPs captured from the `/_blazor`
  connection in `OnCircuitOpenedAsync`/`OnConnectionUpAsync`, Path/Query = current location. The same hooks capture
  `Session["FirstStepsPending"]` into the scoped `UserSessionSnapshot` (the connection request passes `UseSession`).
  The synthetic context has no session: session writes must happen in SSR requests or endpoints.
* Sticky sessions are required for multi-instance hosting (Blazor Server, in-process session/hand-off stores).

## Configuration (tasks 47–49, 64)

* Web.config `<appSettings>` → `appsettings.json` `AppSettings` section (read by Common/i18n/PetaPoco/Updater as
  top-level or `AppSettings:` keys), values verbatim. `appsettings.Production.json` carries the Web.Release.config
  transform (`IsIDE=false`, `SupressMissingResourceException=true`, `DisplayErrorDetails=false`; `compilation debug` has
  no equivalent). `appsettings.Development.json` keeps the Web.config (debug) values. Optional `PathBase` key for a virtual
  directory (passed to `CommonConfiguration` and `UsePathBase`).
* Dropped: `ValidationSettings:UnobtrusiveValidationMode` (WebForms-only), `httpHandlers`/`handlers` (replaced by
  endpoints), `pages` settings (WebForms-only), assembly binding redirects, `maxJsonLength` (handled by `AsmxEndpoint`),
  `webServices` protocols (handled by `AsmxEndpoint` GET+POST), `Modules/Update.aspx executionTimeout` (the update runs in
  the UpdateHub, not in a request).
* No `ConnectionStrings`: `Entities.PetaPocoDB()` (`base("")`) is not reachable in a working way — the original
  Web.config had no `<connectionStrings>` either (data access goes through `DbServer.config`).
* **Secrets stay external, as before:** `Resource/Configs/DbServer.config` (database password) and `Updater.config`
  (`ApiUrl` with a GitHub `client_secret`) are not copied into appsettings. Rotate them and move them to user-secrets /
  environment variables.
* Removed: `Web.config`, `Web.Debug.config`, `Web.Release.config`, `Modules/web.config`, `Services/web.config`
  (`customErrors Off`; the ASMX envelope returns `Message` in all environments as before), `Resource/web.config`,
  `db/web.config`. A minimal IIS `web.config` (ASP.NET Core Module, `maxAllowedContentLength=1073741824`, `.backup` mime)
  is the only one left. Upload limit parity: Kestrel/IIS `MaxRequestBodySize` and `FormOptions.MultipartBodyLengthLimit`
  = 1 GB.

## SignalR (tasks 44–46, 51)

* `Hubs/BaseHub.cs`: `Terminate(counter)` → `Clients.All.SendAsync("terminate", counter, catalog)` (catalog of the hub
  caller's global login).
* `Hubs/UpdateHub.cs`: same validation (`await Task.Delay(2000)`, signed-in/admin/elevated, `getNotification`), release
  lookup (`await GetLatestRelease()`, no `.Wait()`), asset by `Config.UpdateKeyword`, same "Cannot Update" messages;
  `UpdateInstaller.Update()` runs via `Task.Run`; progress is broadcast through `IHubContext<UpdateHub>`
  (`updateInstallationNotification`). A null release now reports "no release was found" instead of a NullReferenceException.
* URLs: `/signalr/baseHub`, `/signalr/updateHub` (module hubs `/signalr/dbHub`, `/signalr/dayOperationHub` at the module
  wiring point). No `Microsoft.AspNet.SignalR`, `Owin`, `IAppBuilder` or `GlobalHost` remains in host code.

## Static assets (tasks 52–63, 65)

* `git mv`: `Scripts` → `wwwroot/scripts`, `Stylesheets` → `wwwroot/stylesheets`, `Static` → `wwwroot/static`, `bundles` →
  `wwwroot/bundles` (the `.bundle` definitions stay as documentation), `App_Themes` → `wwwroot/app_themes`, `Views` →
  `wwwroot/views` (`views/modules/Checklists.aspx.html`), `index.html`/`robots.txt` → `wwwroot/`, `Site/offline.html` →
  `wwwroot/site/offline.html`, `Reports/Print.html`, `Reports/Assets/Header.html`, `Reports/Assets/ReadMe.txt` →
  `wwwroot/reports/...`, `MixERP.Net.FrontEnd.vsdoc` → `wwwroot/scripts/`. `App_Themes/MixERP/Skin1.skin` (empty) deleted.
* `Infrastructure/LegacyAssetPathRewriteMiddleware.cs`: for GET/HEAD requests whose first segment is `Scripts`, `Static`,
  `Stylesheets`, `App_Themes`, `bundles`, `Views`, `Site` or `Reports` (any casing), the path is resolved
  case-insensitively against wwwroot and rewritten to the physical casing when a file exists (cached). Legacy URLs in the
  database (`~/Static/images/...`), config, CSS bundles and module literals keep working on Linux; `/Reports/{path}` and
  `/Site/...` pages are untouched because no file matches.
* `wwwroot` is anonymous (Web.config allowed `bundles`, `static/images`, `Scripts` to anonymous users).
* `/Backups/*` is served from `contentRoot/Backups` to **authenticated users only** (hardening: the original root allowed
  anonymous access). `/Resource/Static/**` and `/Resource/Temp/**` are served to authenticated users (hardening: the original Resource/web.config
  allowed `*` before denying `?`, i.e. it was effectively anonymous — see "Second pass"); every other `/Resource` path and every `*.config` returns 404. `db/` is never served.
* Host JS updated to lowercase paths: `scripts/mixerp/master-page/scrud.js` and the `bundles/scripts/master-page(.min).js`
  copies (`/static/Templates/ModalTemplate.html`; `.gzip` regenerated). The `.aspx`/`.Master` references
  (`Scripts/...`, `/Scripts/...`, `../Scripts/...`, `'/Views/Modules/Checklists.aspx.html'`) are replaced with the lowercase
  paths when those files are converted to `.razor`.
* `xsp4.bat` (Mono XSP launcher) deleted: obsolete (`dotnet run` / Kestrel).

## Pages batch A — sign-in, install, account and site pages (tasks 76–83)

| Legacy page | Replacement | Route(s) | Render mode |
|---|---|---|---|
| `SignIn.aspx` | `Components/Pages/SignIn.razor` (`MixERP.Net.FrontEnd.SignIn`, `EmptyLayout`, `[AllowAnonymous]`) | `/`, `/SignIn.aspx` | static SSR |
| `Install.aspx` | `Components/Pages/Install.razor` (`MixERP.Net.FrontEnd.Install`, `EmptyLayout`, `[AllowAnonymous]`) | `/Install.aspx` | static SSR |
| `Site/Account/SignOut.aspx` | `Site/Account/SignOutEndpoint.cs` (`app.MapSignOutEndpoint()`, anonymous GET) | `/Site/Account/SignOut.aspx` | endpoint |
| `Site/Account/ChangePassword.aspx` | `Components/Pages/Site/Account/ChangePassword.razor` (`MixERPWebpage`, `[Authorize]`) | `/Site/Account/ChangePassword.aspx` | InteractiveServer |
| `Site/Account/UserProfile.aspx` | `Components/Pages/Site/Account/UserProfile.razor` | `/Site/Account/UserProfile.aspx` | static SSR |
| `Site/RuntimeError.aspx` | `Components/Pages/Site/RuntimeError.razor` | `/Site/RuntimeError`, `/Site/RuntimeError.aspx` | static SSR |
| `Site/AccessIsDenied.aspx` | `Components/Pages/Site/AccessIsDenied.razor` | `/Site/AccessIsDenied.aspx` | static SSR |
| `Site/Exceptions/RestrictedTransactionMode.aspx` | `Components/Pages/Site/Exceptions/RestrictedTransactionMode.razor` | `/Site/Exceptions/RestrictedTransactionMode.aspx` | static SSR |

* SignIn: the programmatic controls are now markup with the same ids/names (`UsernameInputText`, `PasswordInputPassword`,
  `RememberInputCheckBox`, `CompanySelect`, `BranchSelect`, `LanguageSelect`, `SignInButton`) that `SignIn.aspx.js` uses.
  `Session["Challenge"]` is written through `SessionHelper` (JSON) after `Session.LoadAsync()`. `Response.Redirect`
  (offline page, Install, Dashboard) → `NavigationManager.NavigateTo(..., forceLoad)` (a redirect response in static SSR).
  `PageUtility.CheckInvalidAttempts` returning true stops the page. `<body id="SignInBody">`: App.razor owns `<body>`, so
  the page sets `document.body.id` with an inline script before its content renders.
* Install: the 17 inputs, labels and dimmer are ported verbatim; relative `Scripts/...`/`bundles/...` references became
  absolute lowercase paths. `InstallPage_Vars` is emitted by the EmptyLayout script outlet (read only on Save click).
* SignOut: `Session.Remove("UserName")` + cookie `SignOutAsync` + redirect to `/SignIn.aspx`. A `ReturnUrl` (sent by
  `MixERPPageGuard.RequestLoginPageAsync` from interactive circuits) is passed through URL-encoded; non-local return URLs
  are dropped and logged (hardening against open redirects, since SignIn.aspx.js navigates to it after sign-in). The
  endpoint is anonymous so an expired cookie can still reach it (the WebForms page bounced anonymous users through
  `/SignIn.aspx?ReturnUrl=/Site/Account/SignOut.aspx`, which then signed them out right after sign-in).
* ChangePassword: the asp:Button postback is an `@onclick` handler; `OnClientClick="return $('.form').form('validate form');"`
  is `validateChangePasswordForm()` (JS interop; only an explicit `false` cancels). `ChangePassword.aspx.js` now exposes
  `initializeChangePasswordForm()` (also run on document ready), which the page calls after its first interactive render
  because the interactive render replaces the prerendered form the Semantic UI validation was attached to.
* RuntimeError: `SERVER_SOFTWARE` empty (Visual Studio dev server) → `IWebHostEnvironment.IsDevelopment()`; otherwise
  `AppSettings:DisplayErrorDetails == "true"`. The exception comes from `HttpContext.Items["ex"]` (same request) or
  `MixERPException.GetFromSession` (after the redirect). The message is HTML-encoded now (it was a raw Literal).
* UserProfile: the unused public `LinkButton emailLinkButton` field is kept as `ElementReference emailLinkButton` (never
  assigned or rendered, as before); the commented-out handler stays a comment.

## Pages batch B — dashboard, reports, item selector, module host pages (tasks 84–91)

| Legacy URL | New implementation | Render mode | Notes |
|---|---|---|---|
| `/Dashboard/Index.aspx` | `Components/Pages/Dashboard/Index.razor` (MixERPWebpage, `IsLandingPage`) | static SSR (review fix H1; widgets may declare their own render mode) | `Data.Core.Widget.GetWidgets(catalog)` → ordered/grouped → `WidgetRegistry.Resolve` → `DynamicComponent`. `OnControlLoad` is invoked by the Framework `MixERPWidget` base (once, before the first render) — rule in Shared `MODULE-USAGE.md`. Unresolved sources are skipped (Verbose log). |
| `/General/ItemSelector.aspx` | `Components/Pages/General/ItemSelector.razor` (`@layout EmptyLayout`) | InteractiveServer (prerendered; the selector renders in the interactive pass only — review fix LOW4) | `<ScrudItemSelector>` with the 9 property values; `ResourceClassName` from the query; `GetAssembly`/`GetAssemblyByName` kept (private, uncalled as before). jQuery CDN `//code.jquery.com/jquery-1.9.1.js` → identical local `/scripts/jquery-1.9.1.js`. `<form id="form1" onsubmit="return false;">`. |
| `/Reports/ReportViewer.aspx?Id=` | `Components/Pages/Reports/ReportViewer.razor` (MixERPWebReportPage, `@layout MixERPReportMaster`) | InteractiveServer, `prerender: false` (review fix LOW4) | No parameters → panel `display:none`, report initialized while its parameters are set (`AutoInitialize`, like the Page_Init `InitializeReport()`). Parameters → one row per parameter (`<label for='{key}_text_box'>` + input bound to a dictionary) + `UpdateButton`; click → `BindParameters` → `AddParameterToCollection` (collection cleared first: each postback used a new report) → `InitializeReport()`. `ValidateRequest=false` has no equivalent. |
| `/Reports/{path}` | `Components/Pages/Reports/ReportMaster.razor` (inline `<script runat=server>` Page_Init ported) | static SSR | iframe `PageUtility.ResolveUrl("~/Reports/ReportViewer.aspx?Id=" + path)`; style section. |
| `/Reports/Assets/Header.aspx` | `Reports/Assets/HeaderEndpoint.cs` → `RazorComponentResult<HeaderDocument>` (`Components/Reports/HeaderDocument.razor`), `.RequireAuthorization()` | endpoint | MixERPWebpage checks (culture, LoginId==0 → SetCurrentLogin, force-logoff) through `MixERPPageGuard.RunPageChecksAsync`. Output: bare document with `<div>{header}</div><span id="reportheader"></span>`, no blazor.web.js. |
| `/Modules/{*path}` (`*.mix`) | `Components/Pages/Modules/Default.razor` + `ModuleHost.razor` + `Components/Layout/ModuleHostLayout.razor` | static page + InteractiveServer plugin | **Module `.mix` URLs stored in `core.menus` resolve to the module components' own `@page "/Modules/<Module>/<path>.mix"` routes** (module contract); the catch-all is reached only when no module component routes the path. It keeps the plugin-hosting logic for components registered with `ModuleRegistry.Map(path, type[, masterPageId])` (MODULE WIRING POINT): MasterPageId (from `Map` or the component's `[MasterPage]` attribute, never from an instance — review fix LOW5) → `<LayoutView>` layout, RemoveTheme (no-op), ValidDateRequest/OverridePath/IsLandingPage, `DynamicComponent` with `HostedByPage=true` (Initialize() is not called again). Unresolved → empty `<div class="container">`. |
| `/Modules/FirstSteps.aspx` | `Components/Pages/Modules/FirstSteps.razor` (`IsLandingPage`) | static SSR | Angular `ng-include '/views/modules/Checklists.aspx.html'`, `/scripts/underscore/underscore-min.js`, `/scripts/Pages/Modules/Checklists.aspx.js`. |
| `/Modules/Update.aspx` | `Components/Pages/Modules/Update.razor` | static SSR (`OnInitializedAsync`) | Admin/dev-mode/localhost access check; denied → Log.Information + the AccessIsDenied content rendered in place (`Server.Execute`; the release panel is not rendered after the denial). `GetLatestRelease` failure → up-to-date panel. Asset by `Config.UpdateKeyword`. Release body rendered as markup (as `<%= %>`). The updateHub script is kept verbatim on the SignalR façade (`updateInstallationNotification` / `installUpdates`; `connectionListener` is called by the layout after `hub.start()`). |

Framework change: `MixERP.Net.Framework.Controls.MixERPWidget` now overrides `SetParametersAsync` to invoke
`OnControlLoad` once per instance (see above). `wwwroot/reports/Print.html` icon paths lowercased (`/static/Icons/...`).

## ASMX services → minimal-API endpoints (tasks 92–98)

`Services/*.asmx` (+ `.asmx.cs`) are deleted. Each service's logic now lives in a plain static class
(`Services/Checklists.cs`, `Menu.cs`, `User.cs`, `Install.cs`, `Office.cs`), and `Services/ServiceEndpoints.cs`
(`app.MapFrontEndServices()`, called once from Program.cs) maps them through the Shared `AsmxEndpoint.MapAsmx`. That
helper maps GET+POST, binds parameters case-insensitively from the JSON body/form/query, returns `200 {"d": value}`
(Newtonsoft, Microsoft date format, PascalCase), returns `500 {"Message","StackTrace":"","ExceptionType"}` on
exceptions, and disables antiforgery. The URLs have not changed.

| URL (GET/POST) | Handler | Auth | Response (`d`) | JS caller |
|---|---|---|---|---|
| `/Services/Checklists.asmx/GetFirstSteps` | `Checklists.GetFirstSteps()`: `FirstStep.GetAll().OrderBy(o => o.Order)` → `List<Checklist>` | `RequireAuthorization` | array of `{Name, Icon, Category, CategoryAlias, Order, Description, Status, Message, NavigateUrl}` | `scripts/Pages/Modules/Checklists.aspx.js:66` (`$scope.checklist = msg.d`) |
| `/Services/Menu.asmx/GetMenus` | `Menu.GetMenus()` (LoginView → `Navigation.GetMenus()`) | `RequireAuthorization` | JSON **string** (double-encoded, as before) | `scripts/mixerp/master-page/menu.js:231` and `bundles/scripts/master-page(.min).js` (`JSON.parse(msg.d)`) |
| `/Services/User.asmx/Authenticate` | `User.Authenticate(catalog, username, password, rememberMe, language, branchId)` + HttpContext/ISession | `AllowAnonymous` | `"OK"` or a message | `scripts/Pages/SignIn.aspx.js:128` (`msg.d === "OK"`) |
| `/Services/Install.asmx/SaveOffice` | `Install.SaveOffice(16 strings)` | `AllowAnonymous` | `true`; validation errors → 500 `Message` | `scripts/Pages/Install.aspx.js:91` (`msg.d`, `xhr.responseText`) |
| `/Services/Office.asmx/GetOffices` | `Office.GetOffices(catalog)` | `AllowAnonymous` | `DbGetOfficesResult[]` (original property names) | `scripts/Pages/SignIn.aspx.js:119` (`bindBranchSelect(msg.d)`; error → `JSON.parse(xhr.responseText).Message`) |

What changed in the port:
- `User.Authenticate`: `Thread.Sleep` is now `await Task.Delay(...)`. The delay is `attempts * 10000` ms when
  `PageUtility.InvalidPasswordAttempts(session) > 3`, else 1000 ms.
- `Session["Challenge"]` is read from `ISession` as the JSON text that `SessionHelper.AddSessionKey` writes in
  SignIn.razor (plain text is also accepted). An empty challenge returns `Titles.AccessIsDenied`.
- The IP that used to come from `REMOTE_ADDR` now comes from `HttpContext.Connection.RemoteIpAddress`.
- After a successful sign-in, the endpoint calls `AppUsers.SetCurrentLogin`, then
  `MixERPWebpage.SetAuthenticationTicket(HttpContext, ...)` (cookie `SignInAsync`). It then stores
  `Session["FirstStepsPending"]` as a JSON boolean, which `UserSessionSnapshot` / `MixERPMasterPage` read back.
- Invalid sign-ins and `MixERPException`s still increment the session counter (`InvalidPasswordAttempts(session, 1)`).
- `Install.SaveOffice`: the 3 validations and the `Convert.ToDateTime` parsing (current request culture) are kept,
  as is `Log.Warning` + rethrow.
- `Office.GetOffices`: any exception still becomes `Log.Error` + `MixERPException(Titles.AccessIsDenied)`.
- Hardening: Menu and Checklists now require an authenticated user. They return user-scoped data, and anonymous
  calls never produced a meaningful result.
- `Services/web.config` (`customErrors Off`) is gone. The envelope returns `Message` in every environment, as before.

**SECURITY NOTE (unchanged behaviour, flagged for follow-up):** `/Services/Install.asmx/SaveOffice` is anonymous and,
as in the original, has **no "already installed" guard**. Only the Install *page* redirects to SignIn once offices
exist, so the endpoint can still be called directly after installation to create another office and admin user.
Recommended follow-up: in `Install.SaveOffice`, refuse the call when `Data.Office.Offices.GetOffices(catalog)` already
returns rows (or put the endpoint behind an install-mode flag). Behaviour was intentionally not changed in this
migration.

JS callers sweep (task 98) covered host `wwwroot` (excluding vendor libs), `Components/**/*.razor` and the Shared layouts:
- The only `.asmx/` callers are the 5 above, and all 5 resolve to the endpoints in the table. The response shapes match
  (`msg.d`; errors via `xhr.responseText` → `.Message`).
- No `<script src="/signalr/hubs">` remains. The layouts load `/lib/microsoft-signalr/signalr.min.js` and
  `/scripts/mixerp/signalr-hubs.js` (the `$.connection` façade).
- The remaining `$.connection` hits are the old `jquery.signalR*.js` library (overridden by the façade),
  `Update.razor`'s `$.connection.updateHub.*` (served by the façade), and comments.
- `notification.js` links `/Modules/Update.aspx` and `/Modules/FirstSteps.aspx`, which route to
  `Components/Pages/Modules/Update.razor` and `FirstSteps.razor` (`@page` literals).

## Integration (tasks 99–107)

### Host contract — every seam call (task 100)

| Seam | Where | Library contract |
|---|---|---|
| `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)`, `DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance)` | Program.cs, first statements | DbFactory, PetaPoco, BackOffice.Data, Finance.Data |
| `CommonConfiguration.Configure(config, contentRoot, PathBase)` | before the logger and again after `Build()` | Common, HtmlParser, ReportManager, Updater, ScrudFactory, WebControls.Common |
| `PetaPocoConfiguration.Configure(config, contentRoot)` | before the logger and after `Build()` | PetaPoco, Entities |
| `HttpContextProvider.Configure(CircuitAwareHttpContextAccessor)` | after `Build()` | Framework (AppUsers, MixERPException, PageUtility), all controls |
| `CacheFactory.Configure(IMemoryCache)` | after `Build()` | Framework/ApplicationState |
| `I18nConfiguration.Configure(config, contentRoot, IMemoryCache)` | after `Build()` | i18n, PartyControl, StockAdjustmentFactory, ReportEngine |
| `UpdaterConfiguration.Configure(config)` | after `Build()` | Updater |
| `CurrencylayerHttp/OpenExchangeRatesHttp.Configure(IHttpClientFactory)` (+ named clients) | after `Build()` | CurrencyConversion.* |
| `ApplicationStateBag.Current`, `MixERPException.RuntimeErrorPath = "~/Site/RuntimeError"` | after `Build()` | Shared, Framework |
| Force-load of FirstSteps and both currency converters (reflection discovery), plus **every `MixERP.*.dll` in the application directory** (`LoadApplicationAssemblies`, added in task 102) | after `Build()` | FirstSteps, CurrencyConversion, Common `MapCommonEmbeddedScripts` |
| `WidgetRegistry.RegisterAssemblies(ModuleRegistry.Assemblies)` | after `Build()` | Shared (dashboard) |
| `GlobalLogin.CreateTable()` (sync, try/catch) | before the pipeline | Entities (Application_Start #4) |
| Services: `AddScoped<ClientPageRegistry>`, `AddMemoryCache`, `AddDistributedMemoryCache`, `AddSession`, `AddRazorComponents().AddInteractiveServerComponents()`, `AddCascadingAuthenticationState`, `AddSignalR`, cookie auth, `AddAuthorization`, 1 GB Kestrel/IIS/Form limits, `UpdateCheckHostedService`, `ReportInstallerHostedService` | builder | Common, all WebControls, AttachmentFactory, ReportManager, Updater |
| Endpoints: `MapStaticAssets`, `MapCommonEmbeddedScripts`, `MapI18nResources`, `MapAttachmentFactoryEndpoints().RequireAuthorization()`, `MapStockTransactionViewEndpoints().RequireAuthorization()` (after `UseSession`), `MapSignOutEndpoint`, `MapReportHeaderEndpoint`, `MapFrontEndServices`, hubs, `MapRazorComponents<App>()` | pipeline | each library's `Map*` |

### Route / endpoint table (inventory A)

| Legacy URL | New implementation |
|---|---|
| `/`, `/SignIn.aspx` | `Components/Pages/SignIn.razor` |
| `/Install.aspx` | `Components/Pages/Install.razor` |
| `/Site/Account/SignOut.aspx` | `Site/Account/SignOutEndpoint.cs` (GET endpoint) |
| `/Site/Account/ChangePassword.aspx`, `/Site/Account/UserProfile.aspx` | `Components/Pages/Site/Account/*.razor` |
| `/Site/RuntimeError`, `/Site/RuntimeError.aspx` | `Components/Pages/Site/RuntimeError.razor` |
| `/Site/AccessIsDenied.aspx`, `/Site/Exceptions/RestrictedTransactionMode.aspx` | `Components/Pages/Site/...` |
| `/Dashboard/Index.aspx` | `Components/Pages/Dashboard/Index.razor` |
| `/General/ItemSelector.aspx` | `Components/Pages/General/ItemSelector.razor` |
| `/Reports/ReportViewer.aspx?Id=`, `/Reports/{path}` | `Components/Pages/Reports/ReportViewer.razor`, `ReportMaster.razor` |
| `/Reports/Assets/Header.aspx` | `Reports/Assets/HeaderEndpoint.cs` (`RazorComponentResult<HeaderDocument>`) |
| `/Modules/{*path}` (`*.mix`), `/Modules/FirstSteps.aspx`, `/Modules/Update.aspx` | `Components/Pages/Modules/{Default,FirstSteps,Update}.razor` (+ module `@page` routes) |
| `/Services/{Checklists,Menu,User,Install,Office}.asmx/<Method>` | `Services/ServiceEndpoints.cs` (`AsmxEndpoint.MapAsmx`) |
| `/signalr/baseHub`, `/signalr/updateHub` | `Hubs/BaseHub.cs`, `Hubs/UpdateHub.cs` (module hubs: module contract) |
| `/Resources.js` | `MapI18nResources()` |
| `/FileUploadHanlder.ashx`, `/FileUploadHanlder.asmx/UndoUpload` | `MapAttachmentFactoryEndpoints()` |
| `/_mixerp/scripts/{assembly}/{**resource}` (was WebResource.axd) | `MapCommonEmbeddedScripts()` |
| `/_mixerp/stock-transaction-view/merge/{token}` | `MapStockTransactionViewEndpoints()` |
| `ScriptResource.axd`, `{resource}.axd` ignore route | removed (no ASP.NET AJAX) |
| `/Backups/*.backup` | authenticated static branch, `.backup` → `application/octet-stream` |
| `/Resource/Static/**`, `/Resource/Temp/**` | authenticated static branch; `*.config` and other `/Resource` paths → 404 |
| static html (`/Reports/Print.html`, `/Reports/Assets/Header.html`, `/site/offline.html`, `/index.html`, `/robots.txt`, `/Views/Modules/Checklists.aspx.html`) | `wwwroot` (+ legacy casing rewrite) |

### Auth table (inventory C)

| Legacy rule | New |
|---|---|
| Forms auth (`/SignIn.aspx`, 60 min sliding, ticket 30 min, Name = global login id, persistent = rememberMe) | cookie auth with the same values (`Program.cs`, `MixERPWebpage.SetAuthenticationTicket`) |
| `Modules/web.config` deny `?` | `Components/Pages/Modules/_Imports.razor` `@attribute [Authorize]`; module pages carry `[Authorize]` (module contract) |
| `Resource/web.config` deny `?`; `db/web.config` deny `*` | authenticated `/Resource` branch; `db/` never served |
| `bundles`, `static/images`, `Scripts` allow `?` | `wwwroot` anonymous |
| MixERPWebpage OnInit (login, LoginId==0 → SetCurrentLogin, force log-off, culture) | Shared `MixERPWebpage` / `MixERPPageGuard`, `[Authorize]` on the pages |
| MixERPUserControl CheckAccessLevel / CheckTransactionPostingStatus | Shared `MixERPUserControl` (forced navigation to AccessIsDenied / RestrictedTransactionMode) |
| Update.aspx admin/dev/localhost check; UpdateHub IsValidRequest | `Update.razor`; `UpdateHub` (`[Authorize]`) |
| User.asmx challenge + throttling + invalid attempts | `Services/User.cs` (`await Task.Delay`) |
| Services anonymous (Office, User, Install) | `.AllowAnonymous()` |
| Menu, Checklists | `.RequireAuthorization()` (hardening) |
| Hubs | `[Authorize]` (anonymous negotiate → 401) |

### Background jobs / startup (inventory B)

`LogManager.IntializeLogger` (Program.cs, Serilog file sink), `UpdateCheckHostedService` (`UpdateManager.CheckForUpdatesAsync` →
`ApplicationStateBag.UpdateAvailable`), `ReportInstallerHostedService` (`Repository.DownloadAndInstallReportsAsync`, try/catch +
log), `GlobalLogin.CreateTable()` (sync at startup), `Application_Error` → `ApplicationError.Handle` middleware,
`CacheFactory.Configure(IMemoryCache)`, `I18nConfiguration.Configure(..., IMemoryCache)`. Details: "Startup" section above.

### Static assets, SignalR façade, circuit HttpContext

See the "Static assets", "SignalR" and "Authentication / session" sections above: lowercase wwwroot directories +
`LegacyAssetPathRewriteMiddleware`; `wwwroot/scripts/mixerp/signalr-hubs.js` (`$.connection.<hub>.client/.server`,
`$.connection.hub.start()`) over `@microsoft/signalr` with hubs at `/signalr/<hubName>`; `CircuitAwareHttpContextAccessor`
+ `MixERPCircuitHandler` (AsyncLocal synthetic `HttpContext` per circuit activity) + `UserSessionSnapshot`.

### ScriptManager client lifecycle → `pageLoad()` hook (task 102, new)

All four masters carried `<asp:ScriptManager>`. Its `Sys.Application` load event called the global `pageLoad()` on every
page load. In this app, `scrud.js` (master-page bundle) defines `pageLoad()`: it calls `initializeItemSelector()`, which
turns the `[role=item-selector]` anchors into modal popups and stops them from navigating, and it binds the
`.item-selector`/`.preview` colorbox links. Nothing called it after the migration, so the ScrudFactory host contract
(`preventDefault` on item-selector clicks) was not met on the first page load.

`Layouts/MasterPageMarkup.PageLoadHook` is now emitted at the end of `#form1` in BackendMaster, MixERPMaster,
MixERPBlankMaster and MixERPReportMaster, after the startup scripts (the position of `Sys.Application.initialize()`). It
runs `window.setTimeout(...pageLoad(), 0)` when `pageLoad` is defined (Sys raised load asynchronously too). The
"after each partial postback" call is still made by ScrudForm's `OnAfterRenderAsync`.

### Documented decisions (task 100)

* **axd:** `ScriptResource.axd` and the `{resource}.axd` ignore route have no replacement. `WebResource.axd` is replaced by
  `/_mixerp/scripts/...`.
* **ThreadAbortException branch** of `ApplicationError.Handle` was removed: thread abort does not exist on .NET.
* **Hardening:** `/Backups` and `/Resource/{Static,Temp}` require authentication. Menu/Checklists services require
  authorization. SignOut drops non-local `ReturnUrl`s.
* **Install guard (security flag):** `/Services/Install.asmx/SaveOffice` is anonymous and has no "already installed" guard,
  as in the original. See the SECURITY NOTE above. Behaviour was deliberately not changed.
* **Secrets:** `DbServer.config` (DB password) and `Updater.config` (`ApiUrl` with a GitHub `client_secret`) stay external
  files. Rotate the credentials and move them to user-secrets or environment variables.
* **Windows Desktop runtime is required at run time** (`net10.0-windows`: TransactionChecklist → HtmlParser use WinForms
  `WebBrowser`/GDI+). On Linux the host builds, but `dotnet MixERP.Net.FrontEnd.dll` fails with "Framework
  'Microsoft.WindowsDesktop.App' not found" (verified in task 107).
* **Sticky sessions** are required for multi-instance hosting: Blazor Server circuits, the in-process session
  (`AddDistributedMemoryCache`) and the merge hand-off store. Also configure a shared data-protection key ring.
* **No `InvariantGlobalization`:** i18n/Common need ICU culture data and time zone conversion.
* **CSP:** a Content-Security-Policy must allow `'unsafe-eval'` (`ClientPageRegistry.FlushAsync`, FlagControl,
  StockTransactionView and ScrudForm interop use `eval`) and inline scripts (as the WebForms startup scripts did).
* **Updater product risk:** the Updater downloads upstream MixERP GitHub releases (.NET Framework WebForms builds) and
  overwrites the content root. On this net10 host, disable `AutoSuggestUpdate` (DB `config.mixerp`) or point
  `ApiUrl`/`UpdateKeyword` at net10 release artifacts before using `/Modules/Update.aspx`.
* **Entities `ConnectionStrings`:** none, as in the original Web.config (data access uses `DbServer.config`).
  `Entities.PetaPocoDB()` (`base("")`) therefore stays unusable, as before.
* **Embedded scripts after restart:** WebForms loaded every `bin\*.dll` at start. The host now loads the `MixERP.*.dll`
  assemblies of the application directory at startup, so `/_mixerp/scripts/<assembly>/...` resolves before the first
  component of that library renders. Before this, ScrudFactory's `Scrud.js` returned 404 until a Scrud page had rendered.

## MODULE CONTRACT (for the 8 module migration steps: BackOffice, CRM, Finance, Inventory, Manufacturing, POS, Purchase, Sales)

**(a) References and target framework**
* Replace the `ProjectReference` to `MixERP.Net.FrontEnd.csproj` (all 8 module projects reference it today) with
  `..\..\..\MixERP.Net.FrontEnd.Shared\MixERP.Net.FrontEnd.Shared.csproj`
  (`/data/code/src/FrontEnd/MixERP.Net.FrontEnd.Shared/`). A module must NOT reference the host: the host will reference
  the modules, and the reverse reference would create a cycle.
* The Shared RCL is `net10.0-windows` (Checklist → TransactionChecklist → HtmlParser). **All 8 module projects must
  target `net10.0-windows` with `<EnableWindowsTargeting>true</EnableWindowsTargeting>`** (`Microsoft.NET.Sdk.Razor`). This
  covers CRM, Manufacturing, POS and BackOffice too, which use the Shared bases. Their `*.Data` projects may stay `net10.0`.
* The moved types keep their namespaces: `MixERP.Net.FrontEnd.Base` (`MixERPUserControl`, `TransactionCheckListControl`,
  `WidgetSourceAttribute`, `WidgetRegistry`, `ApplicationStateBag`, `UserSessionSnapshot`), `MixERP.Net.FrontEnd.Controls`
  (`Scrud`, `WebReport`, `Checklist`), `MixERP.Net.FrontEnd.Base.Services` (`AsmxEndpoint`) and `MixERP.Net.FrontEnd`
  (layouts). Full symbol map: `MixERP.Net.FrontEnd.Shared/MODULE-USAGE.md`.

**(b) Pages and layouts**
* Each `.ascx` becomes a `.razor` component that inherits `MixERPUserControl` (or `TransactionCheckListControl`). It carries
  `@page "/Modules/<Module>/<path>.mix"`: the exact URL in `core.menus`, e.g. `/Modules/Sales/Entry/Delivery.mix`. It also
  carries `@attribute [Authorize]` (Modules/web.config denied anonymous users).
* `OnControlLoad` → override (run automatically by `Initialize()`: OnControlLoad → CheckAccessLevel →
  CheckTransactionPostingStatus). `AccessLevel`, `IsRestrictedMode`, `OverridePath`, `IsLandingPage` keep their names.
* `MasterPageId` → `@layout`: `~/MixERPReportMaster.Master` → `@layout MixERPReportMaster`, `~/MixERPBlankMaster.Master` →
  `@layout MixERPBlankMaster`, `~/MixERPMaster.Master` → `@layout MixERPMaster`. With no MasterPageId the Router default
  `BackendMaster` applies. Use the layout sections (`ScriptContentPlaceholder`, `StyleSheetContentPlaceholder`,
  `BottomScriptContentPlaceholder`, `ContentPlaceHolderHead`, `head`), not `<HeadContent>`. `RemoveTheme` is a no-op
  (themes were already off: `pages theme=""`).
* A component served by the `/Modules/{*path}` host through `ModuleRegistry.Map` (no `@page`) declares its directive
  values as metadata — the host never instantiates it to read them: `[MasterPage("~/MixERPReportMaster.Master")]` (or
  `ModuleRegistry.Map(path, type, "~/MixERPReportMaster.Master")`, which wins) and
  `[ModuleControl(OverridePath = "...", IsLandingPage = ..., RemoveTheme = ..., ValidateRequest = ...)]` (both in
  `MixERP.Net.FrontEnd.Base`). A component `@layout` still wins over both.
* Server event handlers need `@rendermode InteractiveServer`. Every UI event of a `MixERPUserControl`/`MixERPWebpage`
  first runs the postback checks (culture + force-logoff flags, `IHandleEvent` in the Shared bases); a component must
  not re-implement `IHandleEvent` itself.
* Prerendering runs `OnInitialized`/data calls twice (prerender + circuit). For expensive work in an interactive page
  either use `@rendermode @(new InteractiveServerRenderMode(prerender: false))` — only when the page supplies NO
  `SectionContent`/`HeadContent`/`AddToMasterPage` content to the static layout (that content reaches the layout only
  in the prerender pass) — or keep prerendering and defer the expensive part (`RendererInfo.IsInteractive`) or carry it
  over with `PersistentComponentState`.
* **`<base href="/">`** (App.razor): all script/style/AJAX/anchor URLs must be absolute (`/Modules/<M>/...`,
  `/scripts/...`, `/bundles/...`, `_content/<Assembly>/...`) — no relative `../Scripts/`, `Scripts/...` or `href="#"`.
  An anchor used as a JavaScript trigger uses `href="javascript:void(0);"` (or an onclick that returns false):
  `href="#"` resolves to `/#` against the base URL and navigates away (inside a colorbox iframe it loads the root page).
* Pages never nest a `<form>`: the layout owns `<form id="form1" onsubmit="return false;">`.

**(c) Widgets**
* Derive from the Framework `MixERPWidget`.
* Add `[WidgetSource("/Modules/<Module>/Widgets/<Name>.ascx")]`, matching `core.widgets.widget_source` verbatim.
* The dashboard (`/Dashboard/Index.aspx`) is **static SSR** (as the WebForms page was a plain render): widgets render
  once, inside `#sortable-container`, and their DOM-ready JavaScript (and the layout's `sortable.js`) binds to the final
  DOM. A widget with server event handlers declares its own render mode (`@rendermode InteractiveServer` on the widget
  component; the `DynamicComponent` then renders it as an interactive island, prerendered + circuit). A widget without
  server events must stay static (no `@rendermode`).

**(d) ASMX services**
* Port each `Services/**/*.asmx` with `endpoints.MapAsmx("/Modules/<Module>/Services/<X>.asmx/<Method>", handler)` (Shared
  `AsmxEndpoint`). Keep every URL and the `{"d": ...}` / `500 {"Message",...}` envelope.
* Chain `.RequireAuthorization()`, since the services sat under the denied `Modules/` folder.
* Expose one `Map<Module>Services(this IEndpointRouteBuilder)` extension.
* URLs used by libraries:
  * StockTransactionFactory: `ItemData.asmx/*`, `PartyData.asmx/*`, `Finance/Services/AccountData.asmx/GetCostCenters`,
    `BackOffice/Services/TaxData.asmx/GetSalesTaxes`.
  * PartyControl: `PartyData.asmx/GetParties|GetPartyView|GetPartyDue|GetShippingAddresses`.
  * StockAdjustmentFactory: `ItemData.asmx/GetStores|GetItems|GetUnits|GetItemCodeByItemId|GetShippers`, `ItemsPopup.mix`.

**(e) Hubs**
* `MixERP.Net.Core.Modules.BackOffice.Hubs.DbHub` → `app.MapHub<DbHub>("/signalr/dbHub")`.
* `MixERP.Net.Core.Modules.Finance.Hubs.DayOperationHub` → `app.MapHub<DayOperationHub>("/signalr/dayOperationHub")`.
* Port both to ASP.NET Core `Hub` (`Clients.All.SendAsync`, `Context.User`, `[Authorize]`, no `.Wait()`/`.Result`).
* Both names are already listed in `ModuleHubs` in `wwwroot/scripts/mixerp/signalr-hubs.js`, so the existing module JS
  (`$.connection.dbHub`, `$.connection.dayOperationHub`) works unchanged. A hub only connects when a page uses it.

**(f) Host wiring to fill in (final wiring step, after the modules build)**
1. `MixERP.Net.FrontEnd.csproj` MODULE WIRING POINT: add a `ProjectReference` to each of the 8 module projects
   (`Modules\BackOffice\MixERP.Net.Core.Modules.BackOffice.csproj`, `...CRM`, `...Finance`, `...Inventory`,
   `...Manufacturing`, `...POS`, `...Purchase`, `...Sales`). Remove the matching `Modules/**` from `DefaultItemExcludes`
   only if a module's files would otherwise be compiled twice; normally keep the exclude.
2. `Components/ModuleRegistry.cs` → `ModuleRegistry.Assemblies`: add `typeof(<any module component>).Assembly` for each
   module. This one list drives the Router `AdditionalAssemblies`, `MapRazorComponents().AddAdditionalAssemblies(...)` and
   `WidgetRegistry.RegisterAssemblies(...)`. Optional: `ModuleRegistry.Map("<Module>/<path>", typeof(X))` for legacy paths
   that are served by the `/Modules/{*path}` host and have no `@page`.
3. Program.cs `MODULE WIRING POINT (services)`: module services, if any. `MODULE WIRING POINT (endpoints)`: the two
   `MapHub` calls, each module's `Map<Module>Services()` and the BackOffice `ImageHandler.ashx` endpoint.

**(g) Module-specific items from the library notes**
* Finance `EODOperation.cs`: Notice → `MessageText` is already done in Finance.Data.
* Finance `Scripts/VoucherVerification.ascx.js`: must not cache `$("#TransactionGridView")` at page load. Look it up when
  used, use delegated handlers, or re-bind on the `transactionview:rebound` event (TransactionViewFactory notes).
* Inventory `PartyData.asmx` / `ItemData.asmx`: keep the URLs and the `{d:}` envelope (see d).
* Merge hand-off: the `"Product"` session key holds a JSON `MergeModel` written by the StockTransactionView merge
  endpoint. Read it only through `SessionHelper.GetSessionKey<MergeModel>("Product")` (StockTransactionFactory does this).
  Never read `Session["Product"]` as an object.
* BackOffice `Handlers/ImageHandler.ashx` → minimal API endpoint at the same URL, using SkiaSharp
  (`SKBitmap.Decode` → `ImageHelper.GetResizedImage(SKBitmap, w, h)`, Common notes).
* Wrap `TransactionView` and `StockTransactionView` consumers in `<ErrorBoundary>`.
* Use `@rendermode InteractiveServer` for every consumer of Scrud, StockTransactionView, TransactionView, Checklist,
  Flag, StockTransactionForm, FormView, Attachment and DateTextBox events.
* Inventory Transfer/TransferDelivery/TransferRequest: keep `<input type="hidden" id="ItemIdHidden" />` and the global
  `StockAdjustmentFactory_FormvView_SaveButton_Callback()`.
* Item selector: the host layouts now call `pageLoad()` once after load (ScriptManager equivalent; see above). ScrudForm
  calls `pageLoad()`/`initializeItemSelector()` after its own re-renders. Module scripts must not define another global
  `pageLoad` (the bundled `scrud.js` owns it). Use `$(function(){...})` or the component's `OnAfterRenderAsync`.
* Sales/Purchase entry pages (StockTransactionForm): interactive render mode, or reach them with a full page load
  (enhanced navigation is already disabled host-wide).

**(h) `MixERPWidget.OnControlLoad` invocation rule (task 84)**
* `Framework/Controls/MixERPWidgetBase.cs` (`MixERPWidget`) calls `OnControlLoad(this, new EventArgs())` itself, exactly
  once per component instance, in `SetParametersAsync`, before `OnInitialized` and the first render.
* Hosts and widgets must not call it again. A widget that overrides `SetParametersAsync` must call
  `base.SetParametersAsync`.
* Static widgets (the default) render once, so `OnControlLoad` runs once. A widget that declares
  `@rendermode InteractiveServer` is prerendered and then rendered in the circuit, so its `OnControlLoad` runs once in
  each pass (use `prerender: false` on the widget when that matters and it supplies no layout content).

## Library host-wiring audit (task 102)

| Library notes | Host requirement | Status |
|---|---|---|
| Common | `AddHttpContextAccessor` (circuit-aware), session, `ClientPageRegistry`, `HttpContextProvider/CommonConfiguration.Configure`, `UseSession`, `MapCommonEmbeddedScripts`, `RenderHead`/`RenderScripts` in layouts, CSP `'unsafe-eval'`, no InvariantGlobalization | wired (Program.cs, `ClientScriptsOutlet` in all layouts); CSP/ICU documented |
| Common (ImageHandler SkiaSharp) | consumer adaptation | module contract (g) |
| i18n | `AddMemoryCache`, `I18nConfiguration.Configure`, `MapI18nResources`, no InvariantGlobalization | wired |
| PetaPoco | legacy timestamp switch, `PetaPocoConfiguration.Configure` | wired |
| DbFactory | legacy timestamp switch | wired |
| Entities | `ConnectionStrings` | not supplied, as in the original (documented) |
| Updater | `UpdaterConfiguration.Configure`, `IsIDE`/`UpdaterConfigFileLocation` keys; secret; product risk | wired; documented |
| ReportManager | `CommonConfiguration`, 3 config keys, hosted service | wired (`ReportInstallerHostedService`) |
| HtmlParser | Windows Desktop runtime; `CommonConfiguration` | wired; runtime documented and verified |
| Framework / ApplicationState | `HttpContextProvider.Configure`, `CacheFactory.Configure` | wired |
| AttachmentFactory | `MapAttachmentFactoryEndpoints().RequireAuthorization()`, 1 GB limits, `Resources.js`, session/auth | wired |
| WebControls.Common | `ClientPageRegistry`, `RenderScripts`, Common/i18n configure, jQuery + jQuery UI + datepicker regional | wired (`libraries.min.js` / master-page bundle) |
| Flag | `ClientPageRegistry`, `popUnder`, `Resources.js`, interactive mode | wired; interactive mode is module contract (g) |
| PartyControl | scripts outlet after `@Body` re-rendering on `Changed`, `MapCommonEmbeddedScripts`, i18n | wired (`ClientScriptsOutlet` after `@Body`, subscribes to `Changed`); PartyData.asmx is module contract (d) |
| ReportEngine | `<HeadOutlet>`, `RenderHead`/`RenderScripts`, `closeWindow` (MixERPReportMaster), `preparePieChart` (bundles), `ReportConfigFileLocation`, cascading auth | wired |
| ScrudFactory | `<form id="form1">`, `<HeadOutlet>`, embedded scripts, item-selector `preventDefault`/`pageLoad`, writable `TempMediaPath` | wired; `pageLoad` hook added in task 102; `TempMediaPath` is the DB `config.scrud_factory` value under the content root (`Resource/Temp` ensured writable) |
| StockAdjustmentFactory | outlet after `@Body` on `Changed`; i18n; globals | wired; `ItemIdHidden`/callback is module contract (g) |
| StockTransactionFactory | session, `_content`, embedded script, `Resources.js`, attachment endpoints, asmx URLs | wired; asmx URLs and entry pages are module contract (d, g) |
| StockTransactionView | `UseSession` before `MapStockTransactionViewEndpoints().RequireAuthorization()`, sticky sessions | wired; documented |
| TransactionChecklist | `ClientPageRegistry`, `~/Resource/Temp/Images` writable, `TransactionChecklistConfigFileLocation`, Windows runtime | wired (EnsureWritableDirectories, appsettings) |
| TransactionViewFactory | `MapStaticAssets`, interactive mode, `<ErrorBoundary>`, `#TransactionGridView` caching | `MapStaticAssets` wired; the rest is module contract (g) |
| BackOffice.Data / Finance.Data | Npgsql legacy switch + provider factory | wired |
| CurrencyConversion.* | `Configure(IHttpClientFactory)` + force-load | wired |
| FirstSteps | force-load | wired |

## Cleanup and verification (tasks 99, 103–107)

* **Task 99:** `Application/FirstSteps.cs` (`CheckIfPending`: IsAdmin && `FirstStep.GetAll().Where(x => x.Status).Any()`)
  is kept in the host, unchanged apart from its usings.
* **Task 103:** the legacy file sweep (`*.aspx|ascx|ashx|asmx|master|Master|svc|Global.asax*`, excluding obj/bin) finds
  225 files, all inside the 8 module project folders. These are out of scope here and are migrated in the module steps:
  BackOffice 54, CRM 9, Finance 37, Inventory 47, Manufacturing 2, POS 2, Purchase 23, Sales 51. There are 0 files in the
  host root, `Site/`, `Reports/`, `Dashboard/`, `General/`, `Services/`, `Hubs/` (no `Startup.cs`) or `Tests/`, and 0
  files directly under `Modules/` (`Default`/`FirstSteps`/`Update` are converted). The empty `Site/Exceptions/` directory was
  removed. Files with `.aspx.js`/`.aspx.html` names under `wwwroot` are JS/HTML assets, and their legacy names are part of
  their URLs.
* **Task 104:** anti-pattern sweep on host + Shared (excluding Modules/Tests/obj/bin), `.cs` and `.razor`. Each of these
  returns 0 hits: `using System.Web`, `System.Web.*` other than `System.Web.HttpUtility`, `HttpContext.Current`,
  `ConfigurationManager`, `NotImplementedException`/`NotSupportedException`, `#if`, `<Compile Remove>`,
  `RazorCompileOnBuild`, `SystemWebAdapters`, `.Result`/`.Wait()`/`GetAwaiter().GetResult()`, and the placeholder phrases.
  The commented-out legacy `EmailReportLinkButton_Click` handler in `UserProfile.razor` is now described in prose.
* **Hollow-page check:** all 14 `@page` components have real ported logic. Each inherits `MixERPWebpage`/
  `MixERPWebReportPage` or has `@inject`/`[Parameter]`, and has an `@code` block with members (FirstSteps/UserProfile
  ports are small because the originals were: `IsLandingPage` only). `Routes.razor` matched only because a comment
  contains the text "@page".
* **Task 105:** Release builds: Shared 0 errors, 2 warnings. Both are kept: CS0649 on the never-assigned private
  `MixERPWebpage.menus`, kept as in the original, and CS3008 on the generated `_Imports`. Host 0 errors, 0 warnings (the 4
  CS3001/CS3002 CLS warnings on `ServiceEndpoints`/`User` were fixed with `[CLSCompliant(false)]`, as on the other
  endpoint classes).

### Gates (task 106) — `--scope-root` host (Shared in brackets)

```
seg_boot_wiring       DBCONTEXT_UNREGISTERED=0 DI_CONTAINER_EMPTY=0 AUTH_SCHEME_MISSING=0 BOOT_WIRING_HOSTS=1 GATE=PASS   [Shared: host=NONE, N/A, PASS]
seg_auth_parity       --baseline 6dd28abb2cba596a2e58a9c64fa84792b6f81184
                      AUTHZ_DEFAULT_DENY_DROPPED=0 AUTHORIZE_ATTR_DROPPED=0 AUTH_PARITY_BASELINE_GUARDED=0 AUTH_PARITY_HEAD_GLOBAL_DENY=1 GATE=PASS
                      (no AUTH_PARITY=INDETERMINATE line; git safe.directory /data/code set)              [Shared: PASS]
seg_config_parity     CONFIG_LEGACY_API=0 CONNSTRING_KEY_SHAPE=0 CONFIG_SHARED_ROOT_SPLIT=0 GATE=PASS              [Shared: NA, PASS]
seg_dangling_endpoint DANGLING_ENDPOINT=0 GATE=PASS                                                                [Shared: NA, PASS]
seg_json_binding      JSON_BINDING_BROKEN=0 JSON_BINDING_NEWTONSOFT_ONLY_PARAMS=0 GATE=PASS                         [Shared: PASS]
```

`git show 6dd28abb:…/Global.asax.cs` and `…/Hubs/Startup.cs` compared with Program.cs: `LogManager.IntializeLogger`,
`UpdateManager.CheckForUpdates`, `Routes.RegisterRoutes`, `GlobalLogin.CreateTable`, `Repository.DownloadAndInstallReports`,
`Application_Error → ApplicationError.Handle` and `app.MapSignalR()` all reappear (see the Startup table). The baseline has no
option lambdas that could have been dropped.

### Smoke run (task 107, Linux, informational)

* `dotnet bin/Release/net10.0-windows/MixERP.Net.FrontEnd.dll` fails on Linux with "Framework 'Microsoft.WindowsDesktop.App',
  version '10.0.0' (arm64) … No frameworks were found", as expected.
* The smoke run used a scratch copy (`/tmp/s7-smoke`; only the copy's runtimeconfig had the WindowsDesktop framework
  removed): `ASPNETCORE_ENVIRONMENT=Development`, `--contentRoot` = project dir, `http://127.0.0.1:5099`, no PostgreSQL
  available. The process was stopped by PID afterwards.

| Request | Result |
|---|---|
| `/SignIn.aspx`, `/` | 302 → `/site/offline.html` (DB unreachable, as before) |
| `/site/offline.html` | 200 |
| `/Resources.js` | 500 Npgsql "Failed to connect" (the resources come from the DB, so this is expected without a DB) |
| `/bundles/scripts/libraries.min.js` | 200 (937,300 B) |
| `/Scripts/jquery-1.9.1.js` (legacy casing rewrite) | 200 |
| `/Static/images/mixerp-logo.png`, `/Views/Modules/Checklists.aspx.html` | 200 |
| `/_mixerp/scripts/MixERP.Net.WebControls.ScrudFactory/MixERP.Net.WebControls.ScrudFactory.Scrud.js` | 200 (404 before the assembly force-load fix), AttachmentFactory/StockTransactionView scripts 200 |
| `/Dashboard/Index.aspx`, `/Modules/Update.aspx`, `/Modules/Sales/Entry/Delivery.mix`, `/General/ItemSelector.aspx`, `/Reports/Assets/Header.aspx`, `/Backups/x.backup` (anonymous) | 302 → `/SignIn.aspx?ReturnUrl=<path>` |
| `/Site/Account/SignOut.aspx` | 302 → `/SignIn.aspx` |
| `/Resource/Configs/DbServer.config` | 404 |
| `POST /Services/Office.asmx/GetOffices` | 500 `{"Message":"Failed to connect…","StackTrace":"","ExceptionType":"Npgsql.NpgsqlException"}` (ASMX envelope; the query is enumerated during serialization, so the exception escapes the try/catch, as in the ASMX original) |
| `POST /Services/Menu.asmx/GetMenus` (anonymous) | 302 → SignIn (RequireAuthorization) |
| `POST /signalr/baseHub/negotiate` (anonymous) | 401 |
| `/lib/microsoft-signalr/signalr.min.js`, `/scripts/mixerp/signalr-hubs.js`, `/_framework/blazor.web.js` | 200 |

## Review fixes

| Finding | Change |
|---|---|
| **H1** dashboard interactive → prerendered DOM replaced, sortable.js / widget DOM-ready JS lost, widget query + `OnControlLoad` twice | `Components/Pages/Dashboard/Index.razor`: `@rendermode InteractiveServer` removed → static SSR, as the WebForms page was. `DynamicComponent` + `WidgetRegistry.Resolve` work unchanged in static rendering; the widget query and each widget's `OnControlLoad` run once per request and the layout's `$('#sortable-container').sortable(...)` binds to the final DOM. Widgets needing server events declare their own `@rendermode` (module contract (c), Shared `MODULE-USAGE.md` "Dashboard widgets"). |
| **H2** layouts render before the page's login check (blank catalog/office/user, empty JS vars, browser culture after restart / cache eviction) | New `MixERPPageGuard.EnsureCurrentLogin(HttpContext)` (Shared): the legacy OnInit rule `Request.IsAuthenticated && AppUsers.GetCurrent().View.LoginId == 0 → AppUsers.SetCurrentLogin()` without the redirect. Called by `Infrastructure/MixERPCultureMiddleware.cs` (after `UseAuthentication`, before endpoints and before the culture is read — DB failures are logged there and resurface in the page check) and at the start of `MixERPMasterPage.OnInitialized` (before `RegisterJavascript` and the layouts' Page_Load). The page-level `RunPageChecksAsync` is unchanged (re-login, redirect to login when the login is gone, force-logoff). |
| **M1** `<base href="/">` turns `href="#"` into navigation to `/` | `ReportViewer.razor` "Close This Form" → `href="javascript:void(0);"` (onclick kept). ScrudFactory `Helpers/ScrudItemSelectorSelectTemplate.cs` (item selector "Select" anchors, inside the colorbox iframe) → `href="javascript:void(0);"` (onclick `sisUpdateValue(...)` kept); library rebuilt. Sweep: no other `href="#"` in host `Components/**`, Shared layouts/markup, or host-owned `wwwroot` JS (`scripts/mixerp`, `scripts/Pages`, `views`, `site`); the remaining hits are vendor libraries (jstree/jQuery UI call `preventDefault`) and `scripts/underscore/index.html` (vendor docs). Module contract (b) states the absolute-URL rule. |
| **M2** interactive-page errors reached RuntimeError without a message (circuit context has no session) | New Shared `Base/RuntimeErrorTokens.cs`: exception info (message, details, constraint) stored in `IMemoryCache` under a random GUID token, 2-minute absolute expiry, bound to the signed-in identity name, removed on first read. `Layouts/LayoutErrorHandler.cs`: when the context has no usable session (circuit, or response already started) → token + `NavigateTo("Site/RuntimeError?error=<token>", forceLoad)`; with a session the old `MixERPException.Handle` (Session["ex"]) path is kept. `RuntimeError.razor`: reads `?error=` (one-time `Take`, consumed even when details are hidden), then falls back to `HttpContext.Items["ex"]` and Session["ex"] as before; Development / `DisplayErrorDetails` gating and HTML encoding unchanged. |
| **M3** force-logoff / culture checks only on first init | `MixERPWebpage` and `MixERPUserControl` re-implement `IHandleEvent.HandleEventAsync`: before each event callback `MixERPPageGuard.RunPageChecksAsync(HttpContext, Navigation, SkipLoginCheck, isFirstInitialization: false)` (= WebForms postback: `SetCulture` + `CheckForceLogOffFlagsAsync`); when it redirected the callback is skipped (`IsRedirecting`). Otherwise `Base/PageEventDispatcher.cs` reproduces `ComponentBase` exactly: `callback.InvokeAsync(arg)`, `StateHasChanged()`, await an incomplete task (cancelled → no render, faulted → rethrow), `StateHasChanged()`. The control runs the checks also when `HostedByPage` (the static host page receives no events). |
| **M4** `DateTimeZoneHandling.Utc` serialized Unspecified (Npgsql legacy) DateTimes as if UTC | New Shared `Base/Services/MicrosoftDateTimeConverter.cs` (DateTime and DateTime?): writes `"\/Date(<ms since 1970-01-01Z>)\/"` with `ToUniversalTime()` for Local/Unspecified values (JavaScriptSerializer semantics), Utc kept; reads `\/Date(ms)\/` (optional offset suffix ignored, result Kind=Utc as JavaScriptSerializer), JSON date tokens, other strings via invariant `DateTime.Parse`, null/empty → null for `DateTime?`. `AsmxEndpoint.CreateSettings`: `DateTimeZoneHandling.Utc` removed, converter added; `MicrosoftDateFormat` kept for DateTimeOffset. Verified: Unspecified 2020-01-01 00:00 on a UTC+05:45 server → `\/Date(1577816100000)\/`; Utc → `\/Date(1577836800000)\/`. |
| **LOW1** production `UseExceptionHandler("/Site/RuntimeError")` re-executed an `[Authorize]` page → possible loop for anonymous failures | New `Site/ErrorEndpoint.cs` (`app.MapErrorEndpoint()`, `/Site/Error`, all methods, `AllowAnonymous`), now the `UseExceptionHandler` target. Signed-in user → `302 /Site/RuntimeError?error=<token>` (exception from `IExceptionHandlerPathFeature`, same gating on the page). If the failing request was the runtime error page itself, or the user is anonymous → minimal static HTML (500, `no-store`, no exception detail, link to `/SignIn.aspx`) — the generic error page remote users got from ASP.NET. No component, no auth requirement → no loop. Development still uses the developer exception page. |
| **LOW2** `RequestLoginPageAsync` deleted every browser cookie | The legacy loop only removed entries from the server-side `Request.Cookies` collection (no browser cookie was expired). Now: `SignOutAsync(cookie scheme)` only; the "Clearing Http Cookies." / "Cleared cookie: {Cookie}." log lines are kept for each request cookie name; session, antiforgery and other cookies survive, as before. |
| **LOW3** cookie `ExpireTimeSpan` 60 vs. 30-minute ticket | **No code change — behaviour already matches.** The sign-in ticket carries explicit `IssuedUtc`/`ExpiresUtc` (30 min), so `ExpireTimeSpan` (60 = forms `timeout`) is not applied to it. A sliding refresh (cookie handler, after half the lifetime) re-issues with the ticket's own span (`ExpiresUtc - IssuedUtc` = 30 min), exactly like `FormsAuthentication.RenewTicketIfOld` (new ticket = now + old span). Effective: 30-minute sliding authentication, then and now. `ExpireTimeSpan` 60 only applies to a ticket issued without ExpiresUtc (none in this application). Persistent (rememberMe) tickets get a cookie expiry; the legacy first cookie had none until its first renewal — negligible. |
| **LOW4** prerendered interactive pages run data calls twice | `ReportViewer.razor`: `@rendermode @(new InteractiveServerRenderMode(prerender: false))` — it supplies no `HeadContent`/`SectionContent`/`AddToMasterPage` content to the static `MixERPReportMaster` layout; report parsing/queries and the report scripts run once (circuit, `ClientPageRegistry.FlushAsync`). Only the informational `<meta name="generator">` of the ReportEngine (prerender-only) is no longer emitted. `ItemSelector.razor`: has `<HeadContent>` (jQuery, semantic-ui, styles) → prerendering kept; the `ScrudItemSelector` (the view query + grid bind) is rendered only when `RendererInfo.IsInteractive`, so it runs once. A `DataTable` grid state is not serializable through `PersistentComponentState`, hence the deferral. `ModuleHost.razor` (`/Modules/{*path}` plugin host): unchanged (prerendered) — the plugins are unknown module components that may rely on prerendered layout content; the module contract (b) tells module authors how to choose. |
| **LOW5** `Modules/Default.razor` instantiated the plugin (`Activator.CreateInstance`) to read MasterPageId etc. | Metadata only: `ModuleRegistry.Map(path, type, masterPageId)` (new overload; `Map(path, type)` kept) + `ModuleRegistry.ResolveMasterPageId(path)`; new Shared attributes `[MasterPage("~/MixERPReportMaster.Master")]` and `[ModuleControl(OverridePath, IsLandingPage, RemoveTheme, ValidateRequest)]`. Precedence: component `@layout` → `Map` master page → `[MasterPage]` → `BackendMaster`. No instance is created (no unset `[Inject]`, no Dispose of an unrendered component). Module contract (b) and Shared `MODULE-USAGE.md` updated. |
| **LOW6** default data-protection key store → cookies invalid after restart in containers | `Program.cs`: `AddDataProtection().SetApplicationName("MixERP").PersistKeysToFileSystem(<contentRoot>/Resource/Keys)`; the directory is created at startup. The `/Resource` static branch serves only `Resource/Static/**` and `Resource/Temp/**` (`IsServableResourcePath`, `*.config` excluded), so `Resource/Keys` is never served (404). Keys are stored unencrypted at rest by the application (DPAPI/certificate protection not enabled because a container re-creation would make DPAPI-protected keys unreadable): restrict the directory to the application identity and mount `Resource/` on a persistent volume in containers. `Resource/Keys/**` is excluded from publish (csproj `None Include ... Exclude`) and git-ignored, so a developer key ring is never shipped. |

## Second pass — module host wiring

All 8 module RCLs are wired into the host (the MODULE WIRING POINTs are filled in):

* `MixERP.Net.FrontEnd.csproj`: `ProjectReference`s to `Modules/{BackOffice,CRM,Finance,Inventory,Manufacturing,POS,Purchase,Sales}`
  (sources stay excluded from the host compile by `DefaultItemExcludes Modules/**`). Publish items:
  `Modules/Finance/Reports/Source/**`, `Modules/Purchase/Reports/Source/**` (Inventory and Sales publish their report XML
  through `Link` items in their own csproj), and `Modules/*/Package.xml` + `Modules/*/SQL/**` (all but Inventory, which
  publishes its own) — the same package layout the old `MixERPPublish.pubxml` produced (it copied `Modules/**` minus sources).
  Verified with `dotnet publish`: all 26 report XML files land at `Modules/<Module>/Reports/Source/` under the content root
  where `ReportEngine` resolves `~/Modules/<Module>/Reports/Source/*.xml`.
* `Components/ModuleRegistry.cs`: `Assemblies` = `BackOffice.Index`, `CRM.Index`, `Finance.Index`, `Inventory.Index`,
  `Manufacturing.Index`, `POS.Index`, `Purchase.Index`, `Sales.Delivery` assemblies → Router `AdditionalAssemblies`,
  `MapRazorComponents<App>().AddAdditionalAssemblies(...)`, `WidgetRegistry.RegisterAssemblies(...)`.
* `Program.cs`: `MapBackOfficeEndpoints()`, `MapHub<DbHub>("/signalr/dbHub")`, `MapFinanceEndpoints()`,
  `MapHub<DayOperationHub>("/signalr/dayOperationHub")`, `MapInventoryEndpoints()`, `MapPurchaseEndpoints()`,
  `MapSalesEndpoints()`. CRM, Manufacturing and POS have pages only. No module registers DI services.
* Static web assets: BackOffice and Sales use `StaticWebAssetBasePath=Modules/<Module>` → `/Modules/<Module>/Scripts/...`;
  Finance, Inventory and Purchase are served at `/_content/MixERP.Net.Core.Modules.<Module>/...`. Every module script/style
  URL referenced from razor/JS is present in the host static web assets manifest (scripted check), and published under
  `wwwroot/Modules/{BackOffice,Sales}` and `wwwroot/_content/...`.
* Verification: host build and full solution build (`dotnet build MixERP.Net.sln -c Release`) 0 errors; 202 `@page`
  routes in FrontEnd, no duplicates; gates (scope = host dir) seg_boot_wiring, seg_config_parity, seg_dangling_endpoint,
  seg_json_binding, seg_auth_parity (baselines bb756c50 and 6dd28abb) all `GATE=PASS`. Smoke run on Linux (WindowsDesktop
  framework stripped from a temp copy of the runtimeconfig only for the smoke test; no DB): module pages and endpoints
  302 → `/SignIn.aspx?ReturnUrl=...`, module hubs negotiate 401, module static assets 200 at both URL styles,
  `/SignIn.aspx` → `/site/offline.html` (DB unavailable, as before).
* Notes from the review (LOW, kept deliberately):
  - `/Resource/{Static,Temp}`: the original `Resource/web.config` listed `<allow users="*"/>` BEFORE `<deny users="?"/>`,
    so it was effectively anonymous. The migrated branch requires an authenticated user — this is deliberate HARDENING,
    not parity. No anonymous consumer of `/Resource` exists (SignIn/Install do not use it; e-mailed checklists attach files).
  - ASMX ports accept GET and POST because the original Web.config enabled the `HttpGet` protocol (parity). Security
    follow-up: restrict state-changing methods (`Transactions.asmx/Approve|Reject`, `*/Save`, `Attachments.asmx/DeleteAttachment`)
    to POST; all module JS already uses POST for them.
  - `StockTransactionForm.js` references a never-existing `ItemData.asmx/CountItemInStockByUnitName` from a dead function
    (pre-existing, unchanged).
