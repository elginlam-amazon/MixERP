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
using MixERP.Net.Entities.Core;
using MixERP.Net.Framework.Controls;
using MixERP.Net.Framework.Http;
using MixERP.Net.Common;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Base class of the MixERP pages (Blazor components with an <c>@page</c> route).
    ///     <para>
    ///         The legacy <c>InitializeCulture</c> + <c>OnInit</c> duties (culture, login / LoginId==0 re-login,
    ///         force-logoff flags) run once, before the derived page's <c>OnInitialized</c>, through
    ///         <see cref="MixERPPageGuard" />. When they issue a redirect the page is not initialized or rendered
    ///         (the WebForms redirect ended the request); <see cref="IsRedirecting" /> is then true.
    ///     </para>
    ///     <para>
    ///         Every UI event of an interactive page (the WebForms postback) first runs the postback part of the checks
    ///         — culture and the force-logoff flags (InitializeCulture + OnInit with IsPostBack = true) — and the event
    ///         handler is skipped when they redirected the browser to the login page.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public class MixERPWebpage : MixERPWebPageBase, IHandleEvent
    {
        private string currentPage;
#pragma warning disable CS0649 // Never assigned in the legacy page either; only read by the uncalled legacy VerifyAccess/GetMenu.
        private Menu[] menus;
#pragma warning restore CS0649
        private bool pageChecksDone;

        /// <summary>
        ///     The pages, having no actual entry on database menu table, can have an OverridePath
        ///     which can be set to an existing page.
        /// </summary>
        public virtual string OverridePath { get; set; }

        /// <summary>
        ///     The pages which do not have actual entry on database menu table, but rather serve as placeholders are landing
        ///     pages.
        /// </summary>
        public virtual bool IsLandingPage { get; set; }

        /// <summary>
        ///     Set this to true for pages where you do not need users to be logged in.
        /// </summary>
        public bool SkipLoginCheck { get; set; }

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
        ///     True when the page checks redirected the browser; the page is then neither initialized nor rendered.
        /// </summary>
        protected bool IsRedirecting { get; private set; }

        public static void RedirectToRootPage(NavigationManager navigation)
        {
            MixERPPageGuard.RedirectToRootPage(null, navigation);
        }

        public static void RedirectToRootPage(HttpContext context)
        {
            MixERPPageGuard.RedirectToRootPage(context, null);
        }

        /// <summary>
        ///     Signs the user off and requests the login page (ReturnUrl = current page).
        /// </summary>
        /// <returns>True when a redirect was issued.</returns>
        public async Task<bool> RequestLoginPage()
        {
            this.currentPage = MixERPPageGuard.GetCurrentPage(this.RequestContext, this.Navigation);
            bool redirected = await MixERPPageGuard.RequestLoginPageAsync(this.HttpContext, this.Navigation).ConfigureAwait(true);

            if (redirected)
            {
                this.IsRedirecting = true;
            }

            return redirected;
        }

        /// <summary>
        ///     Issues the authentication cookie (Name = signInId, 30 minutes, persistent = rememberMe).
        /// </summary>
        public static Task SetAuthenticationTicket(HttpContext context, long signInId, bool rememberMe)
        {
            return MixERPPageGuard.SetAuthenticationTicketAsync(context, signInId, rememberMe);
        }

        public override async Task SetParametersAsync(ParameterView parameters)
        {
            parameters.SetParameterProperties(this);

            if (!this.pageChecksDone)
            {
                //InitializeCulture + OnInit (the first initialization of a component is the Blazor !IsPostBack).
                this.pageChecksDone = true;
                bool redirected = await MixERPPageGuard.RunPageChecksAsync(this.HttpContext, this.Navigation, this.SkipLoginCheck).ConfigureAwait(true);

                if (redirected)
                {
                    this.IsRedirecting = true;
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
        ///     The WebForms postback ran InitializeCulture + OnInit (IsPostBack = true: SetCulture and
        ///     CheckForceLogOffFlags) before the event handler. The event callback is invoked only when those checks did
        ///     not redirect; then the component re-renders exactly as <see cref="ComponentBase" /> does (StateHasChanged
        ///     after the synchronous part and again after an asynchronous handler completes).
        /// </summary>
        async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object arg)
        {
            if (this.IsRedirecting)
            {
                return;
            }

            bool redirected = await MixERPPageGuard.RunPageChecksAsync(this.HttpContext, this.Navigation, this.SkipLoginCheck, false).ConfigureAwait(true);

            if (redirected)
            {
                this.IsRedirecting = true;
                this.StateHasChanged();
                return;
            }

            await PageEventDispatcher.InvokeAsync(callback, arg, this.StateHasChanged).ConfigureAwait(true);
        }

        /// <summary>
        ///     Kept from the legacy page (private and not called there either).
        /// </summary>
        private bool VerifyAccess()
        {
            bool policyExists = false;

            if (this.IsLandingPage)
            {
                return true;
            }

            foreach (Menu menu in this.menus)
            {
                if (menu != null && !string.IsNullOrWhiteSpace(menu.Url) &&
                    menu.Url.Replace("~", "").Equals(this.OverridePath))
                {
                    policyExists = true;
                    break;
                }
            }

            if (!policyExists)
            {
                MixERPPageGuard.Navigate(this.HttpContext, this.Navigation, PageUtility.ResolveUrl(MixERPPageGuard.AccessIsDeniedUrl));
            }

            return policyExists;
        }

        /// <summary>
        ///     Kept from the legacy page (private and not called there either): builds the jstree menu markup.
        /// </summary>
        private string GetMenu(int menuId)
        {
            string menu = string.Empty;
            if (menuId.Equals(0))
            {
                return menu;
            }

            Menu[] items = menus.Where(m => m.ParentMenuId.Equals(menuId)).ToArray();

            if (items.Length > 0)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    if (i == 0)
                    {
                        menu += "<ul>";
                    }

                    //If this menu has any children, fetch them.
                    string childMenu = GetMenu(items[i].MenuId);
                    string id = items[i].MenuId.ToString(CultureInfo.InvariantCulture);
                    string url = string.IsNullOrWhiteSpace(items[i].Url)
                        ? "javascript:void(0);"
                        : PageUtility.ResolveUrl(items[i].Url);

                    string cssClass = string.Empty;
                    string dataJSTree = string.Empty;
                    string dataSelected = string.Empty;

                    if (string.IsNullOrWhiteSpace(childMenu))
                    {
                        dataJSTree = "data-jstree='{\"type\":\"file\"}'";
                    }

                    if (url.Equals(this.OverridePath))
                    {
                        dataSelected = "data-selected='true'";
                        cssClass = "class='expanded'";
                        dataJSTree = "data-jstree='{\"type\":\"active\"}'";
                    }

                    string anchor = "<a href='" + url + "'>" + items[i].MenuText + "</a>";

                    menu += string.Format(Thread.CurrentThread.CurrentCulture,
                        "<li id='node{0}' {1} {2} data-menucode='{3}' {4}>",
                        id, cssClass, dataSelected, items[i].MenuCode, dataJSTree);


                    menu += anchor;
                    menu += childMenu;
                    menu += "</li>";

                    if (i == items.Length - 1)
                    {
                        menu += "</ul>";
                    }
                }
            }


            return menu;
        }
    }
}
