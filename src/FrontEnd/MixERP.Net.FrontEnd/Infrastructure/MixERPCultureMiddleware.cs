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
using System.Data.Common;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Framework;
using MixERP.Net.FrontEnd.Base;
using Serilog;

namespace MixERP.Net.FrontEnd.Infrastructure
{
    /// <summary>
    ///     Per-user culture (localization surface D). Runs after <c>UseRequestLocalization()</c> (Accept-Language,
    ///     the former <c>&lt;globalization culture="auto" uiCulture="auto"&gt;</c>) and after <c>UseAuthentication()</c>:
    ///     when the signed-in user's login view has a culture, it becomes the request's CurrentCulture/CurrentUICulture.
    ///     This is the same rule as <c>MixERPWebpage.SetCulture()</c> (InitializeCulture) in the Shared base, applied to
    ///     every request — including the <c>/_blazor</c> connection, whose culture the interactive circuit inherits.
    ///     <para>
    ///         Before the culture is read, the legacy OnInit re-login runs (<see cref="MixERPPageGuard.EnsureCurrentLogin" />:
    ///         authenticated and the cached login view has LoginId == 0 → <c>AppUsers.SetCurrentLogin(globalLoginId)</c>).
    ///         After an application restart or a cache eviction the first request with a valid cookie therefore finds
    ///         the login in the cache before anything renders: the layouts (which initialize before the page's own
    ///         checks) show the catalog/office/user and register the JavaScript variables, and the user's culture is
    ///         applied. The page-level checks still run and redirect to the login page when the login is gone.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public sealed class MixERPCultureMiddleware
    {
        private readonly RequestDelegate next;

        public MixERPCultureMiddleware(RequestDelegate next)
        {
            this.next = next;
        }

        public Task InvokeAsync(HttpContext context)
        {
            if (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated)
            {
                long globalLoginId;

                if (long.TryParse(context.User.Identity.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out globalLoginId) && globalLoginId > 0)
                {
                    RestoreLogin(context, globalLoginId);

                    string cultureName = AppUsers.GetCurrent(globalLoginId).View.Culture;

                    if (!string.IsNullOrWhiteSpace(cultureName))
                    {
                        try
                        {
                            CultureInfo culture = new CultureInfo(cultureName);
                            CultureInfo.CurrentCulture = culture;
                            CultureInfo.CurrentUICulture = culture;
                        }
                        catch (CultureNotFoundException ex)
                        {
                            Log.Warning("The culture {Culture} of login #{GlobalLoginId} is invalid. {Exception}", cultureName, globalLoginId, ex.Message);
                        }
                    }
                }
            }

            return this.next(context);
        }

        /// <summary>
        ///     The OnInit re-login (LoginId == 0 → SetCurrentLogin). A database failure is logged and not thrown here
        ///     (this middleware also runs for hubs, services and asset endpoints); the page-level check repeats the
        ///     re-login and surfaces the failure through the normal error handling, as the WebForms OnInit did.
        /// </summary>
        private static void RestoreLogin(HttpContext context, long globalLoginId)
        {
            try
            {
                MixERPPageGuard.EnsureCurrentLogin(context);
            }
            catch (Exception ex) when (ex is DbException || ex is MixERPException || ex is InvalidOperationException)
            {
                Log.Warning("Could not restore the login #{GlobalLoginId}. {Exception}", globalLoginId, ex.Message);
            }
        }
    }
}
