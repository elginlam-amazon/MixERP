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
using System.Threading;
using Microsoft.AspNetCore.Http;

namespace MixERP.Net.FrontEnd.Infrastructure
{
    /// <summary>
    ///     The host's <see cref="IHttpContextAccessor" /> (design decision 3). The libraries (AppUsers,
    ///     MixERPException.Handle, PageUtility, ...) read the request through
    ///     <c>MixERP.Net.Framework.Http.HttpContextProvider.Current</c>, which is configured with this accessor.
    ///     <list type="bullet">
    ///         <item>
    ///             Inside a Blazor circuit activity (an event handler, a render, a lifecycle method running on the
    ///             circuit) it returns the synthetic per-activity <see cref="HttpContext" /> installed by
    ///             <see cref="MixERPCircuitHandler" />: the circuit user, the circuit's service scope and the
    ///             connection's scheme/host/path base/IP addresses.
    ///         </item>
    ///         <item>Otherwise it returns the real request context (static SSR, prerendering, endpoints, hubs).</item>
    ///     </list>
    /// </summary>
    [CLSCompliant(false)]
    public sealed class CircuitAwareHttpContextAccessor : IHttpContextAccessor
    {
        private static readonly AsyncLocal<HttpContext> CircuitContext = new AsyncLocal<HttpContext>();
        private readonly HttpContextAccessor requestAccessor = new HttpContextAccessor();

        public HttpContext HttpContext
        {
            get { return CircuitContext.Value ?? this.requestAccessor.HttpContext; }
            set { this.requestAccessor.HttpContext = value; }
        }

        /// <summary>
        ///     The real request context only (never the synthetic circuit context). In a circuit this is the
        ///     long-lived <c>/_blazor</c> connection request.
        /// </summary>
        public HttpContext RequestHttpContext
        {
            get { return this.requestAccessor.HttpContext; }
        }

        /// <summary>
        ///     Installs the synthetic circuit context for the current async flow. AsyncLocal values flow into the
        ///     awaited continuations of the caller only, so the value never leaks into other requests or circuits.
        /// </summary>
        internal static void SetCircuitContext(HttpContext context)
        {
            CircuitContext.Value = context;
        }

        internal static HttpContext CurrentCircuitContext
        {
            get { return CircuitContext.Value; }
        }

        internal static void ClearCircuitContext()
        {
            CircuitContext.Value = null;
        }

        public override string ToString()
        {
            return CircuitContext.Value != null ? "CircuitAwareHttpContextAccessor(circuit)" : "CircuitAwareHttpContextAccessor(request)";
        }
    }
}
