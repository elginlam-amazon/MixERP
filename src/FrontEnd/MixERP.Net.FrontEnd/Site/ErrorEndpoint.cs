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
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using MixERP.Net.FrontEnd.Base;
using Serilog;

namespace MixERP.Net.FrontEnd.Site
{
    /// <summary>
    ///     The anonymous target of the production exception handler (<c>UseExceptionHandler("/Site/Error")</c>).
    ///     <para>
    ///         Re-executing the runtime error page directly could loop: <c>/Site/RuntimeError</c> requires a signed-in user,
    ///         so an anonymous failure would be challenged/redirected from inside the error handler. This endpoint never
    ///         requires authentication and never renders a component:
    ///     </para>
    ///     <list type="bullet">
    ///         <item>
    ///             signed-in user → <c>302 /Site/RuntimeError?error=&lt;token&gt;</c> (the exception is handed over through
    ///             <see cref="RuntimeErrorTokens" />; the page applies the Development / DisplayErrorDetails gating and HTML
    ///             encoding, as for any other runtime error). When the failing request was the runtime error page itself,
    ///             the minimal page below is rendered instead (no redirect loop);
    ///         </item>
    ///         <item>
    ///             anonymous user → a minimal, static <c>500</c> error document without any exception detail (the generic
    ///             ASP.NET "Runtime Error" page remote users got from the WebForms application) with a link to the sign-in page.
    ///         </item>
    ///     </list>
    /// </summary>
    [CLSCompliant(false)]
    public static class ErrorEndpoint
    {
        public const string Pattern = "/Site/Error";

        private const string RuntimeErrorPage = "/Site/RuntimeError";

        private const string MinimalDocument =
            "<!DOCTYPE html><html><head><meta charset=\"utf-8\" /><title>MixERP</title></head><body>" +
            "<h1>An Exception Occurred</h1>" +
            "<p>The request could not be completed. Please try again later.</p>" +
            "<p><a href=\"{0}\">Sign In</a></p>" +
            "</body></html>";

        public static IEndpointConventionBuilder MapErrorEndpoint(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            //Every method: the exception handler re-executes the failing request's method (GET, POST, ...).
            return endpoints.Map(Pattern, HandleAsync).AllowAnonymous();
        }

        private static async Task HandleAsync(HttpContext context)
        {
            IExceptionHandlerPathFeature feature = context.Features.Get<IExceptionHandlerPathFeature>();
            Exception exception = feature != null ? feature.Error : null;
            string failedPath = feature != null ? feature.Path : null;

            bool authenticated = context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated;
            bool failedOnErrorPage = failedPath != null &&
                                     failedPath.StartsWith(RuntimeErrorPage, StringComparison.OrdinalIgnoreCase);

            if (authenticated && !failedOnErrorPage && !context.Response.HasStarted)
            {
                string target = context.Request.PathBase.Add(new PathString(RuntimeErrorPage)).ToString();

                if (exception != null)
                {
                    IMemoryCache cache = context.RequestServices.GetRequiredService<IMemoryCache>();
                    string token = RuntimeErrorTokens.Store(cache, exception, context.User.Identity.Name);
                    target += "?" + RuntimeErrorTokens.QueryKey + "=" + Uri.EscapeDataString(token);
                }

                context.Response.Redirect(target);
                return;
            }

            if (failedOnErrorPage)
            {
                Log.Warning("The runtime error page failed; rendering the minimal error document. {Exception}", exception);
            }

            if (context.Response.HasStarted)
            {
                return;
            }

            context.Response.StatusCode = exception != null ? StatusCodes.Status500InternalServerError : StatusCodes.Status200OK;
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-store";

            string signIn = context.Request.PathBase.Add(new PathString("/SignIn.aspx")).ToString();
            string html = string.Format(System.Globalization.CultureInfo.InvariantCulture, MinimalDocument,
                System.Net.WebUtility.HtmlEncode(signIn));

            await context.Response.WriteAsync(html, Encoding.UTF8).ConfigureAwait(false);
        }
    }
}
