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
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MixERP.Net.WebControls.StockTransactionViewFactory.Helpers;
using Newtonsoft.Json;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    /// <summary>
    ///     HTTP endpoints contributed by the stock transaction view. The host calls
    ///     <c>app.MapStockTransactionViewEndpoints()</c> after <c>app.UseSession()</c>.
    /// </summary>
    public static class StockTransactionViewEndpoints
    {
        public const string MergePathPrefix = "/_mixerp/stock-transaction-view/merge/";

        /// <summary>The session key the merged model is stored under (read by StockTransactionFactory).</summary>
        public const string MergeSessionKey = "Product";

        /// <summary>Application-relative ("~/") URL of the merge hand-off for a token.</summary>
        public static string GetMergeUrl(string token)
        {
            return "~" + MergePathPrefix + Uri.EscapeDataString(token ?? string.Empty);
        }

        /// <summary>
        ///     Maps <c>GET /_mixerp/stock-transaction-view/merge/{token}</c>: stores the merge model of the one-time token
        ///     in the session under "Product" (formerly Session["Product"] = model) and redirects to the merge
        ///     URL (Response.Redirect(link)). The endpoint inherits the host's authorization policies.
        /// </summary>
        public static IEndpointConventionBuilder MapStockTransactionViewEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            return endpoints.MapGet(MergePathPrefix + "{token}", (Func<HttpContext, string, IResult>)HandleMerge);
        }

        private static IResult HandleMerge(HttpContext context, string token)
        {
            MergeHandoffEntry entry;

            if (!MergeHandoffStore.TryTake(token, out entry))
            {
                return Results.NotFound();
            }

            if (entry.UserName != null && !IsSameUser(context, entry.UserName))
            {
                return Results.NotFound();
            }

            if (!IsLocalUrl(entry.Url))
            {
                return Results.BadRequest();
            }

            ISessionFeature sessionFeature = context.Features.Get<ISessionFeature>();
            ISession session = sessionFeature == null ? null : sessionFeature.Session;

            if (session == null)
            {
                ILoggerFactory loggerFactory = context.RequestServices.GetService<ILoggerFactory>();

                if (loggerFactory != null)
                {
                    loggerFactory.CreateLogger(typeof(StockTransactionViewEndpoints).FullName)
                        .LogError("Cannot hand off the merged transactions: session state is not enabled. Call app.UseSession() before app.MapStockTransactionViewEndpoints().");
                }

                return Results.Problem("Session state is not enabled, so the merged transactions cannot be handed off.", statusCode: StatusCodes.Status500InternalServerError);
            }

            // The same JSON format SessionHelper.AddSessionKey writes; read it with SessionHelper.GetSessionKey<MergeModel>("Product").
            session.SetString(MergeSessionKey, JsonConvert.SerializeObject(entry.Model));

            context.Response.Headers.CacheControl = "no-store";
            return Results.Redirect(entry.Url);
        }

        private static bool IsSameUser(HttpContext context, string userName)
        {
            if (context.User == null || context.User.Identity == null || !context.User.Identity.IsAuthenticated)
            {
                return false;
            }

            return string.Equals(context.User.Identity.Name, userName, StringComparison.Ordinal);
        }

        private static bool IsLocalUrl(string url)
        {
            if (string.IsNullOrEmpty(url) || url[0] != '/')
            {
                return false;
            }

            return url.Length == 1 || (url[1] != '/' && url[1] != '\\');
        }
    }
}
