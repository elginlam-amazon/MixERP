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
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.ScrudFactory.Helpers;

namespace MixERP.Net.WebControls.ScrudFactory
{
    /// <summary>
    ///     Item selector (lookup popup) for the views of the SCRUD factory. Formerly a WebForms CompositeControl.
    ///     Usage: <c>&lt;ScrudItemSelector ID="ScrudSelector" Catalog="@catalog" TopPanelCssClass="…" … /&gt;</c>.
    ///     The schema and the view are read from the <c>Schema</c> and <c>View</c> query string keys.
    /// </summary>
    [CLSCompliant(false)]
    public sealed partial class ScrudItemSelector : ComponentBase, IDisposable
    {
        /// <summary>Reference to the container div (formerly the Panel child control).</summary>
        public ElementReference container;

        /// <summary>Reference to the FilterTextBox input (formerly the TextBox child control).</summary>
        public ElementReference filterInputText;

        /// <summary>Reference to the FilterDropDownList select (formerly the DropDownList child control).</summary>
        public ElementReference filterSelect;

        /// <summary>Reference to the GoButton input (formerly the Button child control).</summary>
        public ElementReference goButton;

        /// <summary>The search grid (formerly the MixERPGridView child control).</summary>
        public MixERPGridView searchGridView;

        private bool initialized;
        private string initializedSignature;

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        [Inject]
        private NavigationManager Navigation { get; set; }

        /// <summary>
        ///     Ports CreateChildControls: AddJavascript, LoadItemSelector, then Initialize(Catalog), in the original order.
        ///     Runs once, and again when Catalog, ResourceClassName or the Schema/View query keys change (the control
        ///     tree was built once per request in WebForms; component state replaces ViewState between events).
        /// </summary>
        protected override void OnParametersSet()
        {
            string signature = string.Join("|", this.Catalog, this.ResourceClassName, this.GetSchema(), this.GetView());

            // Presentation (CSS classes, sizes) always reflects the current parameters.
            this.AddJavascript();
            this.LoadItemSelector();

            if (this.initialized && string.Equals(this.initializedSignature, signature, StringComparison.Ordinal))
            {
                return;
            }

            this.initialized = true;
            this.initializedSignature = signature;
            this.Initialize(this.Catalog);
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            try
            {
                // Interactive rendering: execute the registered script reference (ScrudItemSelector.js) once per
                // circuit; static rendering emits it through the layout's RenderScripts().
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
            catch (InvalidOperationException)
            {
                // JS interop is not available (static rendering); the layout's RenderScripts() emits the script.
            }
        }

        private void SetGridDataSource(DataTable table)
        {
            // Formerly: using (var table = ...) { searchGridView.DataSource = table; searchGridView.DataBind(); }
            // The grid binds during the next render, so the table is kept and released when replaced or disposed.
            DataTable previous = this.searchGridViewDataSource;
            this.searchGridViewDataSource = table;

            // An unbound GridView rendered nothing; once DataBind ran it rendered rows or the empty data row.
            this.searchGridViewBound = true;

            if (previous != null && !ReferenceEquals(previous, table))
            {
                previous.Dispose();
            }
        }

        #region IDisposable

        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
            }
        }

        private void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            this.container = default(ElementReference);
            this.filterSelect = default(ElementReference);
            this.filterItems.Clear();
            this.filterInputText = default(ElementReference);
            this.goButton = default(ElementReference);

            if (this.selectTemplate != null)
            {
                this.selectTemplate.Dispose();
                this.selectTemplate = null;
            }

            if (this.searchGridViewDataSource != null)
            {
                this.searchGridViewDataSource.Dispose();
                this.searchGridViewDataSource = null;
            }

            this.searchGridView = null;

            this.disposed = true;
        }

        #endregion
    }
}
