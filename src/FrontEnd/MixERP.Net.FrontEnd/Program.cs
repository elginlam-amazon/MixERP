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

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using MixERP.Net.FrontEnd.Application;

namespace MixERP.Net.FrontEnd
{
    /// <summary>
    ///     ASP.NET Core host. The Web Forms application itself (Global.asax, Web.config, pages,
    ///     ASMX services and handlers) keeps running unchanged on WebFormsForCore; this class
    ///     replaces IIS and runs the SignalR startup (Hubs.Startup) that OWIN used to run.
    /// </summary>
    public static class Program
    {
        public static void Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            builder.Services.AddSignalR();
            builder.Services.AddAuthentication(FormsTicketAuthenticationHandler.SchemeName)
                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, FormsTicketAuthenticationHandler>(
                    FormsTicketAuthenticationHandler.SchemeName, null);

            WebApplication app = builder.Build();

            app.UseRequestFiltering();

            // SignalR hubs are ASP.NET Core endpoints, mapped by Hubs.Startup (formerly the OWIN startup);
            // everything else falls through to Web Forms.
            app.UseRouting();
            app.UseAuthentication();
#pragma warning disable ASP0014 // Deliberate: the hub endpoints must run before the catch-all Web Forms middleware below.
            app.UseEndpoints(endpoints => new Hubs.Startup().Configuration(endpoints));
#pragma warning restore ASP0014

            // The site relies on extensionless page routes (see Application\Routes.cs) and on the
            // Web.config authorization rules for static content, so every remaining request goes to Web Forms.
            // Integrated mode matches the IIS integrated pipeline the site was configured for (system.webServer handlers and modules).
            app.UseWebForms(options => options.UseIntegratedMode().HandleAllRequestsWithWebForms());

            app.Run();
        }
    }
}
