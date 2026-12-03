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


using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Entities.Contracts;
using MixERP.Net.Framework.Controls;
using MixERP.Net.Framework.Http;
using Serilog;
using System;
using System.Threading.Tasks;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Base class of the MixERP module controls (Blazor components; a module control is routable on its own
    ///     with <c>@page "/Modules/&lt;path&gt;.mix"</c>).
    ///     <para>
    ///         Before the derived component's <c>OnInitialized</c>, once per component instance:
    ///         <list type="number">
    ///             <item>
    ///                 the MixERPWebpage page-level checks (culture, login / LoginId==0 re-login, force-logoff flags) —
    ///                 skipped when <see cref="HostedByPage" /> is true because the hosting MixERPWebpage already ran them;
    ///             </item>
    ///             <item><see cref="Initialize" />: OnControlLoad → CheckAccessLevel → CheckTransactionPostingStatus.</item>
    ///         </list>
    ///         A redirect (login page, access denied, restricted transaction mode) stops the component: it is not
    ///         initialized or rendered and <see cref="IsRedirecting" /> is true (WebForms ended the request).
    ///     </para>
    ///     <para>
    ///         Every UI event of the control (the WebForms postback of its page) first runs the postback part of the
    ///         page checks — culture and the force-logoff flags — also when <see cref="HostedByPage" /> is true (the
    ///         static hosting page receives no events). The handler is skipped when the checks redirected.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public abstract class MixERPUserControl : MixERPUserControlBase, IHandleEvent
    {
        private bool pageChecksDone;
        private bool initialized;

        public virtual bool IsLandingPage { get; set; }

        public override AccessLevel AccessLevel
        {
            get { return AccessLevel.PolicyBased; }
        }

        public bool IsRestrictedMode
        {
            get { return !AppUsers.GetCurrent().View.AllowTransactionPosting.ToBool(); }
        }

        /// <summary>
        ///     Set by a hosting MixERPWebpage (the <c>/Modules/{*path}</c> host) that already ran the page-level checks.
        /// </summary>
        [Parameter]
        public bool HostedByPage { get; set; }

        /// <summary>
        ///     The request context during static SSR / prerendering (null in an interactive circuit).
        /// </summary>
        [CascadingParameter]
        public HttpContext HttpContext { get; set; }

        [Inject]
        protected NavigationManager Navigation { get; set; }

        /// <summary>
        ///     The current request context: the cascading HttpContext during SSR, otherwise the circuit-aware
        ///     context supplied by the host through <see cref="HttpContextProvider" />.
        /// </summary>
        protected HttpContext RequestContext
        {
            get { return this.HttpContext ?? HttpContextProvider.Current; }
        }

        /// <summary>
        ///     True when the checks redirected the browser; the control is then neither initialized nor rendered.
        /// </summary>
        protected bool IsRedirecting { get; private set; }

        public override async Task SetParametersAsync(ParameterView parameters)
        {
            parameters.SetParameterProperties(this);

            if (!this.pageChecksDone)
            {
                this.pageChecksDone = true;

                if (!this.HostedByPage)
                {
                    bool redirected = await MixERPPageGuard.RunPageChecksAsync(this.HttpContext, this.Navigation, false).ConfigureAwait(true);

                    if (redirected)
                    {
                        this.IsRedirecting = true;
                    }
                }

                if (!this.IsRedirecting)
                {
                    this.Initialize();
                }
            }

            if (this.IsRedirecting)
            {
                return;
            }

            //The parameters are already assigned; the ParameterView must not be used after an await.
            await base.SetParametersAsync(ParameterView.Empty).ConfigureAwait(true);
        }

        /// <summary>
        ///     The postback checks (SetCulture + CheckForceLogOffFlags) before the event callback, then the
        ///     <see cref="ComponentBase" /> event behaviour (callback, StateHasChanged, StateHasChanged after an async handler).
        /// </summary>
        async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object arg)
        {
            if (this.IsRedirecting)
            {
                return;
            }

            bool redirected = await MixERPPageGuard.RunPageChecksAsync(this.HttpContext, this.Navigation, false, false).ConfigureAwait(true);

            if (redirected)
            {
                this.IsRedirecting = true;
                this.StateHasChanged();
                return;
            }

            await PageEventDispatcher.InvokeAsync(callback, arg, this.StateHasChanged).ConfigureAwait(true);
        }

        /// <summary>
        ///     OnControlLoad → CheckAccessLevel → CheckTransactionPostingStatus. Runs once per component instance
        ///     (automatically before OnInitialized; an explicit call by a host is a no-op afterwards).
        /// </summary>
        public void Initialize()
        {
            if (this.initialized)
            {
                return;
            }

            this.initialized = true;

            Log.Verbose("{Control} initialized.", this);
            this.OnControlLoad(this, new EventArgs());

            if (!this.CheckAccessLevel())
            {
                return;
            }

            this.CheckTransactionPostingStatus();
        }

        private void CheckTransactionPostingStatus()
        {
            if (this is ITransaction)
            {
                if (!AppUsers.GetCurrent().View.AllowTransactionPosting.ToBool())
                {
                    this.IsRedirecting = true;
                    MixERPPageGuard.Navigate(this.HttpContext, this.Navigation, PageUtility.ResolveUrl(MixERPPageGuard.RestrictedTransactionModeUrl));
                }
            }
        }

        /// <returns>False when access was denied (and the browser was sent to the access denied page).</returns>
        private bool CheckAccessLevel()
        {
            var login = AppUsers.GetCurrent();
            bool hasAccess = true;
            string userName = string.Empty;
            string ipAddress = string.Empty;

            if (login == null || login.View == null)
            {
                hasAccess = false;
            }
            else
            {
                userName = AppUsers.GetCurrent().View.UserName;
                ipAddress = AppUsers.GetCurrent().View.IpAddress;

                bool isDevelopmentMode =
                    DbConfig.GetMixERPParameter(AppUsers.GetCurrentUserDB(), "Mode")
                        .ToUpperInvariant()
                        .Equals("DEVELOPMENT");
                bool isLocalHost = PageUtility.IsLocalhost(this.RequestContext);
                bool adminOnly = (this.AccessLevel.Equals(AccessLevel.AdminOnly) ||
                                  this.AccessLevel.Equals(AccessLevel.LocalhostAdmin));


                if (adminOnly)
                {
                    hasAccess = AppUsers.GetCurrent().View.IsAdmin.ToBool();
                }

                if (hasAccess && isDevelopmentMode)
                {
                    if (this.AccessLevel.Equals(AccessLevel.LocalhostAdmin) && !isLocalHost)
                    {
                        hasAccess = false;
                    }
                }
            }

            if (!hasAccess)
            {
                Log.Information("Access to {Control} is denied to {User} from {IP}.", this,
                    userName, ipAddress);

                this.IsRedirecting = true;
                MixERPPageGuard.Navigate(this.HttpContext, this.Navigation, PageUtility.ResolveUrl(MixERPPageGuard.AccessIsDeniedUrl));
                return false;
            }

            return true;
        }
    }
}
