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
﻿
using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState;
using MixERP.Net.Common;
using MixERP.Net.WebControls.Common.Helpers;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    /// <summary>
    ///     Stock transaction view (formerly a WebForms CompositeControl). Usage:
    ///     <c>&lt;StockTransactionView Text="..." Book="TranBook.Sales" SubBook="SubTranBook.Direct" Catalog="@catalog" OfficeId="@officeId" UserId="@userId" ... /&gt;</c>.
    ///     The markup (the former CreateChildControls output) is in StockTransactionView.razor.
    /// </summary>
    public sealed partial class StockTransactionView : ComponentBase
    {
        private string loadedSignature;
        private string datesSignature;

        /// <summary>
        ///     True after the grid was (re)bound, so the client script must bind the freshly rendered grid DOM.
        /// </summary>
        private bool gridRebound;

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        [Inject]
        private NavigationManager Navigation { get; set; }

        /// <summary>
        ///     Ports the script registration part of CreateChildControls (AddJavascript).
        /// </summary>
        protected override void OnInitialized()
        {
            this.AddJavascript();
        }

        /// <summary>
        ///     Ports CreateChildControls: the DateTextBox OfficeId setters initialized the filter dates, then the
        ///     grid was loaded. It runs on the first parameter set and again whenever a parameter that changes the
        ///     data (catalog, book, office, user, transaction type) changes, never on a plain re-render, which would
        ///     discard the user's filter input.
        /// </summary>
        protected override void OnParametersSet()
        {
            string dates = string.Join("|", this.Catalog, this.OfficeId.ToString(CultureInfo.InvariantCulture));

            if (!string.Equals(dates, this.datesSignature, StringComparison.Ordinal))
            {
                this.datesSignature = dates;
                this.InitializeDates();
            }

            string signature = string.Join("|", this.Catalog, this.Book, this.SubBook, this.OfficeId.ToString(CultureInfo.InvariantCulture),
                this.UserId.ToString(CultureInfo.InvariantCulture), this.IsNonGlTransaction);

            if (string.Equals(signature, this.loadedSignature, StringComparison.Ordinal))
            {
                return;
            }

            this.loadedSignature = signature;
            this.LoadGridView();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            try
            {
                if (firstRender)
                {
                    this.gridRebound = false;

                    // Interactive rendering: the markup now exists in the DOM, so execute the registered scripts once
                    // (static rendering emits them through the layout's RenderScripts()).
                    await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);

                    // The script is delivered once per circuit. When this component is mounted again (interactive
                    // navigation to another view), bind the new elements with the already loaded script.
                    if (this.scriptRegisteredByEarlierMount)
                    {
                        await this.InitializeClientScriptAsync().ConfigureAwait(true);
                    }

                    return;
                }

                if (this.gridRebound)
                {
                    // WebForms re-ran the script on the full-page postback; the grid DOM is new after a re-bind.
                    this.gridRebound = false;
                    await this.InitializeClientScriptAsync().ConfigureAwait(true);
                }
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
        }

        /// <summary>
        ///     The DateTextBox Mode/OfficeId setters initialized the date text from the office's frequency dates
        ///     (nothing when the office id is 0).
        /// </summary>
        private void InitializeDates()
        {
            if (this.OfficeId.Equals(0))
            {
                return;
            }

            FrequencyDates dates = DatePersister.GetFrequencyDates(this.Catalog, this.OfficeId);

            if (dates == null)
            {
                return;
            }

            this.InitializeDateFrom(dates);
            this.InitializeDateTo(dates);
        }

        /// <summary>
        ///     Control.ResolveUrl: resolves "~/" against the application base path. A relative URL is returned unchanged.
        /// </summary>
        private string ResolveUrl(string relativeUrl)
        {
            string resolved = PageUtility.ResolveUrl(relativeUrl);

            if (resolved == "~" || resolved.StartsWith("~/", StringComparison.Ordinal))
            {
                // No request and no configured path base (interactive rendering): use the app base of the circuit.
                string basePath = new Uri(this.Navigation.BaseUri).AbsolutePath.TrimEnd('/');
                resolved = basePath + (resolved.Length == 1 ? "/" : resolved.Substring(1));
            }

            return resolved;
        }
    }
}
