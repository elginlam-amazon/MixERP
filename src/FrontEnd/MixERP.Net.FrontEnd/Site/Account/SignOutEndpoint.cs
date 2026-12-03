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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Serilog;

namespace MixERP.Net.FrontEnd.Site.Account
{
    /// <summary>
    ///     Site/Account/SignOut.aspx (a page without UI: Page_Init removed Session["UserName"], called
    ///     FormsAuthentication.SignOut() and redirected to ~/SignIn.aspx) → a GET endpoint at the same URL. It is an
    ///     endpoint (not a Blazor page) because clearing the authentication cookie needs a response, which an interactive
    ///     render cannot write.
    ///     <para>
    ///         Callers: the master pages' "Sign Out" links, the EOD terminate script at 100%, and
    ///         <c>MixERPPageGuard.RequestLoginPageAsync</c> from interactive circuits
    ///         (<c>/Site/Account/SignOut.aspx?ReturnUrl=&lt;page&gt;</c>), whose ReturnUrl is passed through to the sign-in page.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public static class SignOutEndpoint
    {
        public const string Pattern = "/Site/Account/SignOut.aspx";

        public static IEndpointConventionBuilder MapSignOutEndpoint(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            //Anonymous: an expired cookie must still be able to reach the sign-out (and so the sign-in) page.
            return endpoints.MapGet(Pattern, (Func<HttpContext, Task<IResult>>)SignOutAsync).AllowAnonymous();
        }

        private static async Task<IResult> SignOutAsync(HttpContext context)
        {
            ISession session = context.Features.Get<Microsoft.AspNetCore.Http.Features.ISessionFeature>()?.Session;

            if (session != null)
            {
                await session.LoadAsync().ConfigureAwait(false);
                session.Remove("UserName");
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(false);

            string target = context.Request.PathBase.Add(new PathString("/SignIn.aspx")).ToString();
            string returnUrl = context.Request.Query["ReturnUrl"];

            if (!string.IsNullOrWhiteSpace(returnUrl))
            {
                if (IsLocalUrl(returnUrl))
                {
                    target += "?ReturnUrl=" + Uri.EscapeDataString(returnUrl);
                }
                else
                {
                    //Hardening: never forward an off-site ReturnUrl (SignIn.aspx.js navigates to it after sign-in).
                    Log.Warning("Ignored the non-local ReturnUrl {ReturnUrl} on sign-out.", returnUrl);
                }
            }

            return Results.Redirect(target);
        }

        private static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrEmpty(url) || url[0] != '/')
            {
                return false;
            }

            if (url.Length == 1)
            {
                return true;
            }

            return url[1] != '/' && url[1] != '\\';
        }
    }
}
