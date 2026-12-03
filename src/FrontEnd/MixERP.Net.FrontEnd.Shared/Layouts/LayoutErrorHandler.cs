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
using System.Runtime.ExceptionServices;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Caching.Memory;
using MixERP.Net.Framework;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.Framework.Http;
using Serilog;

namespace MixERP.Net.FrontEnd
{
    /// <summary>
    ///     Error content of the layouts' &lt;ErrorBoundary&gt; around @Body (Global.asax Application_Error →
    ///     ApplicationError.Handle for exceptions raised while the page renders):
    ///     <list type="bullet">
    ///         <item>a <see cref="NavigationException" /> (a page redirect) is re-issued as a forced navigation;</item>
    ///         <item>
    ///             a <see cref="MixERPException" /> (or one wrapped as the inner exception) is stored in session by
    ///             <see cref="MixERPException.Handle(MixERPException, HttpContext)" /> and the browser is sent to
    ///             <see cref="MixERPException.RuntimeErrorPath" />; when no session can carry it (an interactive circuit,
    ///             whose synthetic request context has no session, or a response that already started) the exception
    ///             information is stored under a one-time token (<see cref="RuntimeErrorTokens" />, IMemoryCache, short
    ///             expiry) and the browser is sent to <c>RuntimeErrorPath?error=&lt;token&gt;</c> instead;
    ///         </item>
    ///         <item>
    ///             anything else is rethrown (the legacy <c>throw ex;</c>), so it leaves the boundary and reaches the
    ///             host's exception-handling middleware (ApplicationError + developer exception page / handler).
    ///         </item>
    ///     </list>
    /// </summary>
    [CLSCompliant(false)]
    public sealed class LayoutErrorHandler : ComponentBase
    {
        [Parameter]
        public Exception Exception { get; set; }

        [CascadingParameter]
        public HttpContext HttpContext { get; set; }

        [Inject]
        private NavigationManager Navigation { get; set; }

        [Inject]
        private IMemoryCache Cache { get; set; }

        protected override void OnInitialized()
        {
            Exception ex = this.Exception;

            if (ex == null)
            {
                return;
            }

            NavigationException navigation = ex as NavigationException;

            if (navigation != null)
            {
                this.Navigation.NavigateTo(navigation.Location, true);
                return;
            }

            MixERPException exception = ex as MixERPException;

            if (exception != null)
            {
                Log.Verbose("Handling exception.");
            }
            else
            {
                exception = ex.InnerException as MixERPException;
            }

            if (exception == null)
            {
                // Not a MixERPException: let it propagate (logged by the host's ApplicationError).
                ExceptionDispatchInfo.Capture(ex).Throw();
            }

            HttpContext context = this.HttpContext ?? HttpContextProvider.Current;
            string target = ToRelative(MixERPException.RuntimeErrorPath);

            if (HasUsableSession(context))
            {
                //Session["ex"] + redirect, as before (static SSR / prerendering).
                MixERPException.Handle(exception, context);
            }
            else
            {
                Log.Verbose("No session is available; handing the exception to the runtime error page through a one-time token.");
                string owner = context != null && context.User != null && context.User.Identity != null ? context.User.Identity.Name : null;
                string token = RuntimeErrorTokens.Store(this.Cache, exception, owner);
                target += (target.Contains('?') ? "&" : "?") + RuntimeErrorTokens.QueryKey + "=" + Uri.EscapeDataString(token);
            }

            this.Navigation.NavigateTo(target, true);
        }

        /// <summary>
        ///     True when <see cref="MixERPException.Handle(MixERPException, HttpContext)" /> can store the exception in
        ///     session: a real request with a session whose response has not started.
        /// </summary>
        private static bool HasUsableSession(HttpContext context)
        {
            if (context == null || context.Response.HasStarted)
            {
                return false;
            }

            ISessionFeature feature = context.Features.Get<ISessionFeature>();
            return feature != null && feature.Session != null;
        }

        private static string ToRelative(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            if (path.StartsWith("~/", StringComparison.Ordinal))
            {
                return path.Substring(2);
            }

            return path;
        }
    }
}
