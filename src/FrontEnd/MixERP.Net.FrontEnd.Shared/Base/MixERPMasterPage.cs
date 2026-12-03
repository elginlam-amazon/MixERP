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
using MixERP.Net.Framework.Controls;
using MixERP.Net.Framework.Http;
using MixERP.Net.i18n;
using System;
using System.Globalization;
using System.Threading;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Base class of the MixERP layouts (the WebForms master pages).
    ///     <para>
    ///         <c>OnInitialized</c> (the legacy OnLoad) registers the "MixERPMasterPage" script block with the JavaScript
    ///         variables the client scripts read (culture, formats, user, office, catalog, update, firstStepsPending ...)
    ///         in the scoped <see cref="ClientPageRegistry" />; the layout renders it through the scripts outlet.
    ///     </para>
    ///     <para>
    ///         Layouts cascade <see cref="MasterPlaceHolders" /> (<c>&lt;CascadingValue Value="MasterPlaceHolders"&gt;</c>)
    ///         so that <c>MixERPWebPageBase.AddToMasterPage</c> and <c>&lt;MixERPPlaceHolder Id="..."/&gt;</c> work.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public abstract class MixERPMasterPage : LayoutComponentBase
    {
        private readonly PlaceHolderRegistry masterPlaceHolders = new PlaceHolderRegistry();

        /// <summary>
        ///     The request context during static SSR / prerendering (null in an interactive circuit).
        /// </summary>
        [CascadingParameter]
        public HttpContext HttpContext { get; set; }

        [Inject]
        protected ClientPageRegistry Registry { get; set; }

        [Inject]
        protected UserSessionSnapshot SessionSnapshot { get; set; }

        [Inject]
        protected NavigationManager Navigation { get; set; }

        /// <summary>
        ///     The ContentPlaceHolder registry of this master page; cascade it to the body.
        /// </summary>
        public PlaceHolderRegistry MasterPlaceHolders
        {
            get { return this.masterPlaceHolders; }
        }

        /// <summary>
        ///     The current request context: the cascading HttpContext during SSR, otherwise the circuit-aware
        ///     context supplied by the host through <see cref="HttpContextProvider" />.
        /// </summary>
        protected HttpContext RequestContext
        {
            get { return this.HttpContext ?? HttpContextProvider.Current; }
        }

        protected override void OnInitialized()
        {
            //A layout initializes before the page's SetParametersAsync runs the MixERPWebpage checks, so the OnInit
            //re-login (LoginId == 0 → SetCurrentLogin) runs here first; otherwise the first page after an application
            //restart or a cache eviction would render an empty catalog/office/user and empty JavaScript variables.
            //The host's culture middleware already ran it for the request; this repeats it only when still needed
            //(e.g. the cache entry expired in between). The page's own checks still redirect when the login is gone.
            MixERPPageGuard.EnsureCurrentLogin(this.RequestContext);

            this.RegisterJavascript();
            base.OnInitialized();
        }

        private void RegisterJavascript()
        {
            string script = JSUtility.GetVar("culture", Thread.CurrentThread.CurrentCulture.Name);
            script += JSUtility.GetVar("language", Thread.CurrentThread.CurrentCulture.TwoLetterISOLanguageName);
            script += JSUtility.GetVar("jqueryUIi18nPath", PageUtility.ResolveUrl("~/scripts/jquery-ui/i18n/"));

            script += JSUtility.GetVar("today", DateTime.Now.ToShortDateString());
            script += JSUtility.GetVar("now", DateTime.Now.ToString(CultureInfo.InvariantCulture));

            script += JSUtility.GetVar("user", AppUsers.GetCurrent().View.UserName);
            script += JSUtility.GetVar("office", AppUsers.GetCurrent().View.OfficeName);

            script += JSUtility.GetVar("shortDateFormat", CurrentCulture.GetShortDateFormat());
            script += JSUtility.GetVar("longDateFormat", CurrentCulture.GetLongDateFormat());

            script += JSUtility.GetVar("thousandSeparator", CurrentCulture.GetThousandSeparator());
            script += JSUtility.GetVar("decimalSeparator", CurrentCulture.GetDecimalSeparator());
            script += JSUtility.GetVar("currencyDecimalPlaces", CurrentCulture.GetCurrencyDecimalPlaces());
            script += JSUtility.GetVar("currencySymbol", CurrentCulture.GetCurrencySymbol());


            script += JSUtility.GetVar("today", DateTime.Now.ToShortDateString());
            script += JSUtility.GetVar("shortDateFormat", CurrentCulture.GetShortDateFormat());
            script += JSUtility.GetVar("thousandSeparator", CurrentCulture.GetThousandSeparator());
            script += JSUtility.GetVar("decimalSeparator", CurrentCulture.GetDecimalSeparator());
            script += JSUtility.GetVar("currencyDecimalPlaces", CurrentCulture.GetCurrencyDecimalPlaces());
            script += JSUtility.GetVar("baseCurrencyCode", AppUsers.GetCurrent().View.CurrencyCode);


            script += JSUtility.GetVar("catalog", AppUsers.GetCurrentUserDB());

            script += JSUtility.GetVar("update", this.Update());

            script += JSUtility.GetVar("firstStepsPending", this.GetFirstStepsPending());

            PageUtility.RegisterJavascript("MixERPMasterPage", script, this.Registry, true);
        }

        /// <summary>
        ///     Session["FirstStepsPending"]: read from the request session during SSR/prerender (and kept in the scoped
        ///     snapshot), otherwise from the snapshot captured for the circuit.
        /// </summary>
        private object GetFirstStepsPending()
        {
            if (this.SessionSnapshot == null)
            {
                return UserSessionSnapshot.ReadSessionValue(this.RequestContext, UserSessionSnapshot.FirstStepsPendingKey);
            }

            if (this.HttpContext != null)
            {
                this.SessionSnapshot.Capture(this.HttpContext);
            }
            else if (!this.SessionSnapshot.IsCaptured)
            {
                this.SessionSnapshot.Capture(HttpContextProvider.Current);
            }

            return this.SessionSnapshot.FirstStepsPending;
        }

        private int Update()
        {
            if (ApplicationStateBag.Current.UpdateAvailable &&
                AppUsers.GetCurrent().View.IsAdmin.ToBool())
            {
                return 1;
            }

            return 0;
        }
    }
}
