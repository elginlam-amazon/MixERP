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
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.StockAdjustmentFactory
{
    /// <summary>
    ///     Stock adjustment / transfer entry form. Usage:
    ///     <c>&lt;FormView Text="..." StoreServiceUrl="..." ItemServiceUrl="..." ... /&gt;</c>.
    ///     The markup (formerly built by CreateChildControls) lives in FormView.razor; the client-side
    ///     behaviour lives in the embedded FormView.js, registered through <see cref="ClientPageRegistry" />.
    /// </summary>
    [CLSCompliant(false)]
    public partial class FormView : ComponentBase, IDisposable
    {
        /// <summary>
        ///     Reference to the rendered root container (formerly the HtmlGenericControl "container").
        /// </summary>
        private ElementReference container;

        /// <summary>
        ///     Reference to the value date component rendered in the top panel.
        /// </summary>
        private DateTextBox dateTextBox;

        [Parameter]
        public string ItemIdQuerySericeUrl { get; set; }

        [Parameter]
        public string ItemPopupUrl { get; set; }

        [Parameter]
        public string ItemServiceUrl { get; set; }

        [Parameter]
        public string StoreServiceUrl { get; set; }

        [Parameter]
        public string ShippingCompanyServiceUrl { get; set; }

        [Parameter]
        public string Text { get; set; }

        [Parameter]
        public string UnitServiceUrl { get; set; }

        [Parameter]
        public bool ValidateSides { get; set; }

        [Parameter]
        public bool HideSides { get; set; }

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        protected override void OnInitialized()
        {
            // Same order as the original CreateChildControls(): the inline variables must be
            // registered before FormView.js, which reads them on document.ready.
            this.AddInlineScript();
            this.AddJavascript();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            // Interactive rendering: the markup now exists in the DOM, so execute the registered
            // scripts (static rendering emits them through the layout's RenderScripts()). When an earlier
            // FormView in this circuit already delivered the keys, run this instance's scripts itself.
            try
            {
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
                await this.RunScriptsForThisInstanceAsync().ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
        }

        #region IDisposable

        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
                GC.SuppressFinalize(this);
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            // Release the references to the rendered container and the child DateTextBox
            // (the child component itself is disposed by the renderer that owns it).
            this.container = default(ElementReference);
            this.dateTextBox = null;

            this.disposed = true;
        }

        #endregion
    }
}
