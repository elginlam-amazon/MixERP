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

using System;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MixERP.Net.Entities.Office;
using MixERP.Net.FrontEnd.Application;
using MixERP.Net.ReportManager;
using Serilog;

// ASP.NET Core host for MixERP. Replaces Global.asax (Application_Start / Application_Error), the OWIN SignalR
// start-up class and the <system.web>/<system.webServer> sections of Web.config.
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// <appSettings> of Web.config now live in the "AppSettings" section of appsettings.json (per-environment overrides
// in appsettings.{Environment}.json or environment variables such as AppSettings__DisplayErrorDetails).
MixERP.Net.Framework.AppSettings.Initialize(key => builder.Configuration["AppSettings:" + key]);

builder.Host.UseSerilog();

// <httpRuntime maxRequestLength="1048576" /> and <requestLimits maxAllowedContentLength="1073741824" />.
const long MaxRequestBodySize = 1073741824;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxRequestBodySize);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options => options.MultipartBodyLengthLimit = MaxRequestBodySize);

// <sessionState mode="InProc" timeout="60" /> and the System.Web adapters that keep HttpContext.Current,
// Session, Server.MapPath and HostingEnvironment working for the shared libraries.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddSystemWebAdapters()
    .AddJsonSessionSerializer(options =>
    {
        options.RegisterKey<string>("Challenge");
        options.RegisterKey<bool>("FirstStepsPending");
        options.RegisterKey<int>("InvalidPasswordAttempts");
    })
    .AddWrappedAspNetCoreSession();

// <authentication mode="Forms">: the sign-in cookie carries the global login id as the user name.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/SignIn.aspx";
        options.ExpireTimeSpan = AuthenticationTicket.Lifetime;
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
builder.Services.AddAuthorization();

// Former ASMX script services, now controllers, from the host and from every module assembly.
builder.Services.AddControllers()
    .ConfigureApplicationPartManager(manager => PluginLoader.AddApplicationParts(manager));

builder.Services.AddSignalR();

WebApplication app = builder.Build();

app.UseExceptionHandler(errorApp => errorApp.Run(ApplicationErrorMiddleware.HandleAsync));

app.UseAuthentication();
app.UseMiddleware<LocationAuthorizationMiddleware>();
app.UseStaticFiles(StaticContent.GetOptions(app.Environment));
app.UseRouting();
app.UseAuthorization();
app.UseSession();
app.UseSystemWebAdapters();

app.MapControllers().RequireSystemWebAdapterSession();
app.MapHttpHandler<MixERP.Net.i18n.ResourcesHandler>("/Resources.js");
app.MapHttpHandler<MixERP.Net.WebControls.AttachmentFactory.FileUploadHanlder>("/FileUploadHanlder.ashx").RequireSystemWebAdapterSession();
app.MapHttpHandler<MixERP.Net.Core.Modules.BackOffice.Handlers.ImageHandler>("/Modules/BackOffice/Handlers/ImageHandler.ashx");
app.MapHub<MixERP.Net.FrontEnd.Hubs.BaseHub>("/signalr/baseHub");
app.MapHub<MixERP.Net.FrontEnd.Hubs.UpdateHub>("/signalr/updateHub");
app.MapHub<MixERP.Net.Core.Modules.BackOffice.Hubs.DbHub>("/signalr/dbHub");
app.MapHub<MixERP.Net.Core.Modules.Finance.Hubs.DayOperationHub>("/signalr/dayOperationHub");

// Application_Start
app.Lifetime.ApplicationStarted.Register(() =>
{
    LogManager.IntializeLogger();
    UpdateManager.CheckForUpdates();
    GlobalLogin.CreateTable();
    Repository.DownloadAndInstallReports();
});

app.Run();
