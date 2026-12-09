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
using Microsoft.AspNetCore.Http;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     Applies the folder-level &lt;authorization&gt; rules that the Web.config files of these folders declared:
    ///     /db and /Backups deny everyone, /Modules and /Resource require a signed-in user, and the configuration
    ///     files under /Resource/Configs are never served.
    /// </summary>
    internal sealed class LocationAuthorizationMiddleware
    {
        private readonly RequestDelegate next;

        public LocationAuthorizationMiddleware(RequestDelegate next)
        {
            this.next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            PathString path = context.Request.Path;

            if (path.StartsWithSegments("/db", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWithSegments("/Backups", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWithSegments("/Resource/Configs", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            bool requiresUser = path.StartsWithSegments("/Modules", StringComparison.OrdinalIgnoreCase) ||
                                path.StartsWithSegments("/Resource", StringComparison.OrdinalIgnoreCase);

            if (requiresUser && context.User?.Identity?.IsAuthenticated != true)
            {
                await context.ChallengeAsync();
                return;
            }

            await this.next(context);
        }
    }
}
