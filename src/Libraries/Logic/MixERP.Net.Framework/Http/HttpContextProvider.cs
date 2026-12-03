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
using Microsoft.AspNetCore.Http;

namespace MixERP.Net.Framework.Http
{
    /// <summary>
    ///     Static bootstrap seam that replaces the legacy static request context for library code
    ///     that cannot receive constructor injection. The host must call
    ///     <c>HttpContextProvider.Configure(app.Services.GetRequiredService&lt;IHttpContextAccessor&gt;())</c>
    ///     once at startup (after <c>builder.Services.AddHttpContextAccessor()</c>).
    ///     Until then a default <see cref="HttpContextAccessor" /> is used; it shares the same
    ///     async-local request storage, so it returns the current request whenever the host has
    ///     registered <c>AddHttpContextAccessor()</c>.
    /// </summary>
    [CLSCompliant(false)]
    public static class HttpContextProvider
    {
        private static readonly IHttpContextAccessor DefaultAccessor = new HttpContextAccessor();
        private static IHttpContextAccessor accessor;

        public static bool IsConfigured
        {
            get { return accessor != null; }
        }

        public static HttpContext Current
        {
            get { return (accessor ?? DefaultAccessor).HttpContext; }
        }

        public static void Configure(IHttpContextAccessor httpContextAccessor)
        {
            if (httpContextAccessor == null)
            {
                throw new ArgumentNullException(nameof(httpContextAccessor));
            }

            accessor = httpContextAccessor;
        }
    }
}