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
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.FrontEnd.Base;

namespace MixERP.Net.FrontEnd.Reports.Assets
{
    /// <summary>
    ///     Reports/Assets/Header.aspx (a MixERPWebpage that only rendered a ReportHeader inside a bare HTML document) →
    ///     a GET endpoint at the same URL returning <see cref="HeaderDocument" /> through <c>RazorComponentResult</c>.
    ///     <para>
    ///         The MixERPWebpage duties run first, as the page's InitializeCulture/OnInit did: culture, authenticated &amp;
    ///         LoginId==0 → <c>AppUsers.SetCurrentLogin()</c> (still 0 → login page), force-logoff flags. Unauthenticated
    ///         requests are challenged by <c>RequireAuthorization()</c> (redirect to /SignIn.aspx?ReturnUrl=).
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public static class HeaderEndpoint
    {
        public const string Pattern = "/Reports/Assets/Header.aspx";

        public static IEndpointConventionBuilder MapReportHeaderEndpoint(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            return endpoints.MapGet(Pattern, (Func<HttpContext, Task<IResult>>)GetHeaderAsync).RequireAuthorization();
        }

        private static async Task<IResult> GetHeaderAsync(HttpContext context)
        {
            //No NavigationManager outside a component: a redirect is written to the response directly.
            bool redirected = await MixERPPageGuard.RunPageChecksAsync(context, null, false).ConfigureAwait(true);

            if (redirected)
            {
                return Results.Empty;
            }

            return new RazorComponentResult<HeaderDocument>();
        }
    }
}
