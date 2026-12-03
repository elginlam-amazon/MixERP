/********************************************************************************
Copyright (C) Binod Nepal, Mix Open Foundation (http://mixof.org).

This file is part of MixERP.

MixERP is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

MixERP is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with MixERP.  If not, see <http://www.gnu.org/licenses/>.
***********************************************************************************/

// Program.cs replaces Global.asax (Application_Start / Application_Error), the OWIN Startup (app.MapSignalR())
// and the runtime parts of Web.config (appSettings → appsettings.json, Forms auth → cookie auth, InProc session,
// globalization, handlers, request limits, location authorization).

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Server.IIS;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using MixERP.Net.Common;
using MixERP.Net.Core.Modules.BackOffice.Services;
using MixERP.Net.Core.Modules.Finance;
using MixERP.Net.Core.Modules.Inventory;
using MixERP.Net.Core.Modules.Purchase;
using MixERP.Net.Core.Modules.Sales;
using MixERP.Net.Common.Helpers;
using MixERP.Net.CurrencyConversion.Currencylayer;
using MixERP.Net.CurrencyConversion.OpenExchangeRates;
using MixERP.Net.Entities.Office;
using MixERP.Net.Framework;
using MixERP.Net.Framework.Http;
using MixERP.Net.FrontEnd.Application;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.FrontEnd.Components;
using MixERP.Net.FrontEnd.Hubs;
using MixERP.Net.FrontEnd.Infrastructure;
using MixERP.Net.FrontEnd.Reports.Assets;
using MixERP.Net.FrontEnd.Services;
using MixERP.Net.FrontEnd.Site;
using MixERP.Net.FrontEnd.Site.Account;
using MixERP.Net.i18n;
using MixERP.Net.Updater;
using MixERP.Net.WebControls.AttachmentFactory;
using MixERP.Net.WebControls.StockTransactionViewFactory;
using Npgsql;
using PetaPoco;
using Serilog;

// ---------------------------------------------------------------------------------------------------------------
// ADO.NET provider + Npgsql semantics (Web.config <system.data><DbProviderFactories> Npgsql; Npgsql 2.x DateTime
// behaviour kept for every data library: DbFactory, PetaPoco, Entities, *.Data).
// ---------------------------------------------------------------------------------------------------------------
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
DbProviderFactories.RegisterFactory("Npgsql", NpgsqlFactory.Instance);

const long MaxRequestBodySize = 1073741824; // Web.config maxAllowedContentLength / maxRequestLength=1048576 KB (1 GB)

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string contentRoot = builder.Environment.ContentRootPath;
string configuredPathBase = builder.Configuration["PathBase"];

// ---------------------------------------------------------------------------------------------------------------
// Static configuration seams needed before the logger can read its settings from the database
// (Application_Start called LogManager.IntializeLogger() first). Both only need configuration + content root.
// ---------------------------------------------------------------------------------------------------------------
CommonConfiguration.Configure(builder.Configuration, contentRoot, configuredPathBase);
PetaPocoConfiguration.Configure(builder.Configuration, contentRoot);

// Application_Start #1: LogManager.IntializeLogger() — Serilog file sink, level/directory from the database.
LogManager.IntializeLogger();

// Framework logs flow into the same static Serilog logger the libraries use (Log.Logger is not disposed here).
builder.Host.UseSerilog(Log.Logger, dispose: false);

// ---------------------------------------------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------------------------------------------

// Request context for the libraries (HttpContextProvider). Registered before any framework AddHttpContextAccessor()
// (TryAdd) so the circuit-aware accessor wins (design decision 3).
builder.Services.AddSingleton<CircuitAwareHttpContextAccessor>();
builder.Services.AddSingleton<IHttpContextAccessor>(sp => sp.GetRequiredService<CircuitAwareHttpContextAccessor>());

builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();

// <sessionState mode="InProc" cookieless="UseCookies" timeout="60" />
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options => options.DetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSignalR();

// Common: RegisterJavascript / AddMeta / AddJSReference / date picker registry (per request / per circuit).
builder.Services.AddScoped<ClientPageRegistry>();

// Shared lib state: Application[...] → ApplicationStateBag (singleton); session values needed by circuits.
builder.Services.AddSingleton<ApplicationStateBag>();
builder.Services.AddScoped<UserSessionSnapshot>();
builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, MixERPCircuitHandler>());

// Currency conversion providers (discovered by reflection) use IHttpClientFactory named clients.
builder.Services.AddHttpClient(CurrencylayerHttp.ClientName);
builder.Services.AddHttpClient(OpenExchangeRatesHttp.ClientName);

// <authentication mode="Forms"><forms loginUrl="/SignIn.aspx" timeout="60" slidingExpiration="true"
// defaultUrl="/Dashboard/Index.aspx" /> → cookie authentication. The ticket written at sign-in
// (MixERPWebpage.SetAuthenticationTicket) carries Name = global login id, IsPersistent = rememberMe and a 30-minute
// ExpiresUtc, as the FormsAuthenticationTicket did. Lifetime parity: because the ticket carries its own IssuedUtc/
// ExpiresUtc, ExpireTimeSpan (60, the forms timeout) is not applied to it; a sliding renewal (past half of the lifetime)
// re-issues the ticket with the ORIGINAL span (ExpiresUtc - IssuedUtc = 30 minutes), exactly as FormsAuthentication.
// RenewTicketIfOld did. Effective behaviour, then and now: 30-minute sliding sessions (see MIGRATION-NOTES "Review fixes").
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/SignIn.aspx";
        options.ReturnUrlParameter = "ReturnUrl";
        options.AccessDeniedPath = "/Site/AccessIsDenied.aspx";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
builder.Services.AddAuthorization();

// Data protection (authentication cookie, antiforgery tokens, session cookie, TempData): the key ring is persisted under
// the content root (Resource/Keys) with a fixed application name, so cookies issued before a restart, a redeploy or a
// container re-creation (with Resource/ on a persistent volume) stay valid — the WebForms machineKey equivalent. The
// /Resource static branch serves only Resource/Static and Resource/Temp (IsServableResourcePath), never Resource/Keys.
// The key files are not encrypted at rest by the application: restrict the directory to the application identity.
string dataProtectionKeysDirectory = Path.Combine(contentRoot, "Resource", "Keys");
Directory.CreateDirectory(dataProtectionKeysDirectory);
builder.Services.AddDataProtection()
    .SetApplicationName("MixERP")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDirectory));

// Upload limits (AttachmentFactory FileUploadHanlder.ashx): 1 GB, as Web.config allowed.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxRequestBodySize);
builder.Services.Configure<IISServerOptions>(options => options.MaxRequestBodySize = MaxRequestBodySize);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = MaxRequestBodySize);

// Application_Start #2 and #5 (were async void fire-and-forget calls): run after the host started.
builder.Services.AddHostedService<UpdateCheckHostedService>();
builder.Services.AddHostedService<ReportInstallerHostedService>();

// ===== MODULE WIRING POINT (services) =====
// The 8 module RCLs register their services here in their own migration steps, e.g.:
//   builder.Services.AddScoped<...>();   // module-specific services, if any
// (Their components/pages need no registration beyond Components/ModuleRegistry.cs.)

WebApplication app = builder.Build();

// ---------------------------------------------------------------------------------------------------------------
// Static seams of the migrated libraries (host contract of each library MIGRATION-NOTES.md)
// ---------------------------------------------------------------------------------------------------------------
IMemoryCache memoryCache = app.Services.GetRequiredService<IMemoryCache>();
IHttpClientFactory httpClientFactory = app.Services.GetRequiredService<IHttpClientFactory>();

HttpContextProvider.Configure(app.Services.GetRequiredService<IHttpContextAccessor>()); // Framework (AppUsers, MixERPException, PageUtility)
CacheFactory.Configure(memoryCache);                                                   // Framework per-login cache
CommonConfiguration.Configure(app.Configuration, contentRoot, configuredPathBase);     // Common (appSettings, MapPath, ResolveUrl)
I18nConfiguration.Configure(app.Configuration, contentRoot, memoryCache);              // i18n resources + cache
PetaPocoConfiguration.Configure(app.Configuration, contentRoot);                       // PetaPoco (DbServer.config, provider factory)
UpdaterConfiguration.Configure(app.Configuration);                                     // Updater (IsIDE, Updater.config)
CurrencylayerHttp.Configure(httpClientFactory);
OpenExchangeRatesHttp.Configure(httpClientFactory);
ApplicationStateBag.Current = app.Services.GetRequiredService<ApplicationStateBag>();

// Framework.MixERPException redirects to this page (RuntimeError.razor routes both /Site/RuntimeError and .aspx).
MixERPException.RuntimeErrorPath = "~/Site/RuntimeError";

// Reflection-discovered assemblies must be loaded before they are scanned (the WebForms bin folder loaded every
// assembly at start): FirstSteps (FirstStep.GetAll) and the currency conversion providers.
Assembly[] reflectionDiscoveredAssemblies =
{
    typeof(MixERP.Net.FirstSteps.NewUser.FirstTasks.Party).Assembly,
    typeof(MixERP.Net.CurrencyConversion.Currencylayer.Converter).Assembly,
    typeof(MixERP.Net.CurrencyConversion.OpenExchangeRates.Converter).Assembly
};

foreach (Assembly assembly in reflectionDiscoveredAssemblies)
{
    Log.Verbose("Loaded reflection-discovered assembly {Assembly}.", assembly.GetName().Name);
}

// ASP.NET loaded every bin\*.dll at application start, so WebResource.axd could serve the embedded scripts of any
// control library at any time (e.g. a browser re-requesting ScrudItemSelector.js after an app restart, before a page
// using ScrudFactory has been rendered). MapCommonEmbeddedScripts() looks scripts up in the already-loaded MixERP.*
// assemblies, so the MixERP.* assemblies of the application directory are loaded here, as the bin folder was.
LoadApplicationAssemblies(AppContext.BaseDirectory, "MixERP.*.dll");

// ===== MODULE WIRING POINT (assemblies) =====
// Module assemblies are listed in Components/ModuleRegistry.cs (Router + AddAdditionalAssemblies + widgets).
WidgetRegistry.RegisterAssemblies(ModuleRegistry.Assemblies);

// Application_Start #3: Routes.RegisterRoutes(RouteTable.Routes) → @page routes ("" → SignIn, "Reports/{path}" →
// ReportMaster, "Modules/{*path}" → Modules/Default); the {resource}.axd ignore route has no equivalent.
Log.Information("Registering routes.");

// Application_Start #4: GlobalLogin.CreateTable(), synchronously, after the PetaPoco configuration.
try
{
    GlobalLogin.CreateTable();
}
catch (Exception ex)
{
    // An unreachable database must not stop the host: the sign-in page redirects to /site/offline.html.
    Log.Error("Could not create the global login table. {Exception}.", ex);
}

// Writable content-root directories (attachments, temp images, custom reports, database backups).
EnsureWritableDirectories(contentRoot, "~/Resource/Static/Attachments", "~/Resource/Temp/Images", "~/Resource/CustomReports", "~/Backups");

// ---------------------------------------------------------------------------------------------------------------
// HTTP pipeline
// ---------------------------------------------------------------------------------------------------------------
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".backup"] = "application/octet-stream"; // <mimeMap fileExtension=".backup" .../>

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    // Anonymous-safe error endpoint (Site/ErrorEndpoint.cs): signed-in users are redirected to /Site/RuntimeError with a
    // one-time error token, anonymous users get a minimal error document. Re-executing the [Authorize] runtime error page
    // directly could loop for anonymous failures.
    app.UseExceptionHandler(ErrorEndpoint.Pattern, createScopeForErrors: true);
}

if (!string.IsNullOrWhiteSpace(configuredPathBase))
{
    app.UsePathBase("/" + configuredPathBase.Trim().Trim('/'));
}

// Legacy mixed-case asset URLs (/Scripts, /Static, /Stylesheets, /App_Themes, /bundles, /Views, ...) → wwwroot.
app.UseMiddleware<LegacyAssetPathRewriteMiddleware>();

// wwwroot (+ RCL _content/) — anonymous, as <location path="bundles|static/images|Scripts"> allowed.
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = contentTypeProvider });

app.UseRouting();

// <globalization culture="auto" uiCulture="auto" /> → Accept-Language over all cultures, default "en".
CultureInfo[] allCultures = CultureInfo.GetCultures(CultureTypes.AllCultures)
    .Where(c => !string.IsNullOrEmpty(c.Name))
    .ToArray();

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("en"),
    SupportedCultures = allCultures,
    SupportedUICultures = allCultures,
    FallBackToParentCultures = true,
    FallBackToParentUICultures = true,
    RequestCultureProviders = new List<IRequestCultureProvider> { new AcceptLanguageHeaderRequestCultureProvider() }
};
app.UseRequestLocalization(localizationOptions);

app.UseAuthentication();

// Per-user culture (LoginView.Culture), after authentication.
app.UseMiddleware<MixERPCultureMiddleware>();

app.UseAuthorization();

// /Backups/* (DatabaseBackupDirectory, links generated by the BackOffice DbHub): authenticated users only.
string backupsDirectory = Path.Combine(contentRoot, "Backups");
app.UseWhen(context => context.Request.Path.StartsWithSegments("/Backups"), branch =>
{
    branch.Use(RequireAuthenticatedUser);
    branch.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(backupsDirectory),
        RequestPath = "/Backups",
        ContentTypeProvider = contentTypeProvider
    });
});

// /Resource/Static/** and /Resource/Temp/** (Resource/web.config denied anonymous users). Never Configs/ or *.config.
string resourceDirectory = Path.Combine(contentRoot, "Resource");
app.UseWhen(context => context.Request.Path.StartsWithSegments("/Resource"), branch =>
{
    branch.Use(async (HttpContext context, Func<Task> next) =>
    {
        if (!IsServableResourcePath(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await RequireAuthenticatedUser(context, next);
    });
    branch.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(resourceDirectory),
        RequestPath = "/Resource",
        ContentTypeProvider = contentTypeProvider
    });
});

// db/ (install/patch SQL) is never served: it is outside wwwroot and no branch maps it.

// Session before every endpoint that reads it (asmx ports, merge hand-off, Razor components, the /_blazor connection).
app.UseSession();

// Global.asax Application_Error → ApplicationError.Handle(Server.GetLastError()). Runs inside UseSession so a
// MixERPException can be stored in session and redirected to the runtime error page; anything else is rethrown to
// the developer exception page / exception handler.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        if (!ApplicationError.Handle(ex, context))
        {
            throw;
        }
    }
});

app.UseAntiforgery();

// ---------------------------------------------------------------------------------------------------------------
// Endpoints
// ---------------------------------------------------------------------------------------------------------------
app.MapStaticAssets();

app.MapCommonEmbeddedScripts();                                  // GET /_mixerp/scripts/{assembly}/{**resource} (WebResource.axd)
app.MapI18nResources();                                          // GET/HEAD /Resources.js (Web.config JavascriptResources handler)
app.MapAttachmentFactoryEndpoints().RequireAuthorization();      // /FileUploadHanlder.ashx, POST /FileUploadHanlder.asmx/UndoUpload
app.MapStockTransactionViewEndpoints().RequireAuthorization();   // GET /_mixerp/stock-transaction-view/merge/{token} (after UseSession)

app.MapErrorEndpoint();                                          // /Site/Error (anonymous; production UseExceptionHandler target)
app.MapSignOutEndpoint();                                        // GET /Site/Account/SignOut.aspx (session + cookie sign-out → /SignIn.aspx[?ReturnUrl])
app.MapReportHeaderEndpoint();                                   // GET /Reports/Assets/Header.aspx (ReportHeader document for the print scripts; authorized)
app.MapFrontEndServices();                                       // /Services/{Checklists,Menu,User,Install,Office}.asmx/<Method> (ASMX JSON envelope)

// SignalR 2 (OWIN app.MapSignalR(), /signalr/hubs proxy) → ASP.NET Core hubs at /signalr/<hubName>.
app.MapHub<BaseHub>("/signalr/baseHub");
app.MapHub<UpdateHub>("/signalr/updateHub");

// ===== MODULE WIRING POINT (endpoints) =====
// Module ASMX/ASHX ports (same /Modules/<Module>/Services/X.asmx/<Method> URLs, ASMX JSON envelope, all
// RequireAuthorization()) and the module SignalR hubs (wwwroot/scripts/mixerp/signalr-hubs.js ModuleHubs).
app.MapBackOfficeEndpoints();                                    // TaxData, Attachments, OTS/OpeningInventory, Admin/ReportWriter, Handlers/ImageHandler.ashx
app.MapHub<MixERP.Net.Core.Modules.BackOffice.Hubs.DbHub>("/signalr/dbHub");
app.MapFinanceEndpoints();                                       // AccountData, CurrencyData, EODOperation, Transactions, Entry/JournalVoucher
app.MapHub<MixERP.Net.Core.Modules.Finance.Hubs.DayOperationHub>(FinanceServiceEndpoints.DayOperationHubPath);
app.MapInventoryEndpoints();                                     // ItemData, PartyData, TransferAuthorization/Acknowledgement, Entry/*
app.MapPurchaseEndpoints();                                      // Entry/* (DirectPurchase, GRN, Order, Return)
app.MapSalesEndpoints();                                         // Entry/* (Delivery, DirectSales, Order, Quotation, Receipt, Return)
// CRM, Manufacturing, POS: pages only (Components/ModuleRegistry.cs).

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(ModuleRegistry.Assemblies);

app.Run();

// ---------------------------------------------------------------------------------------------------------------
// Local helpers
// ---------------------------------------------------------------------------------------------------------------
static async Task RequireAuthenticatedUser(HttpContext context, Func<Task> next)
{
    if (context.User == null || context.User.Identity == null || !context.User.Identity.IsAuthenticated)
    {
        await context.ChallengeAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return;
    }

    await next();
}

static bool IsServableResourcePath(PathString path)
{
    PathString remaining;

    if (!path.StartsWithSegments("/Resource", StringComparison.OrdinalIgnoreCase, out remaining))
    {
        return false;
    }

    bool allowedTree = remaining.StartsWithSegments("/Static", StringComparison.OrdinalIgnoreCase)
                       || remaining.StartsWithSegments("/Temp", StringComparison.OrdinalIgnoreCase);

    if (!allowedTree)
    {
        return false;
    }

    string value = remaining.Value ?? string.Empty;
    return !value.EndsWith(".config", StringComparison.OrdinalIgnoreCase);
}

static void LoadApplicationAssemblies(string directory, string searchPattern)
{
    HashSet<string> loaded = new HashSet<string>(
        AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => a.GetName().Name),
        StringComparer.OrdinalIgnoreCase);

    foreach (string file in Directory.EnumerateFiles(directory, searchPattern))
    {
        try
        {
            AssemblyName name = AssemblyName.GetAssemblyName(file);

            if (loaded.Add(name.Name))
            {
                Assembly.Load(name);
                Log.Verbose("Loaded application assembly {Assembly}.", name.Name);
            }
        }
        catch (Exception ex) when (ex is BadImageFormatException || ex is FileLoadException || ex is FileNotFoundException)
        {
            Log.Warning("Could not load the application assembly {File}. {Exception}.", file, ex.Message);
        }
    }
}

static void EnsureWritableDirectories(string root, params string[] virtualPaths)
{
    foreach (string virtualPath in virtualPaths)
    {
        string physical = Path.Combine(root, virtualPath.TrimStart('~').TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

        try
        {
            if (!Directory.Exists(physical))
            {
                Directory.CreateDirectory(physical);
            }

            if (!FileSystemHelper.IsDirectoryWritable(virtualPath))
            {
                Log.Warning("The directory {Directory} is not writable by the application.", physical);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Could not prepare the directory {Directory}. {Exception}.", physical, ex);
        }
    }
}
