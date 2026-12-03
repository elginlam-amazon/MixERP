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
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.TransactionChecklist
{
    /// <summary>
    ///     Transaction checklist shown after a transaction is posted. Blazor replacement of the former WebForms
    ///     CompositeControl. Usage: <c>&lt;TransactionChecklistForm Text="..." ReportPath="~/..." ... /&gt;</c>.
    ///     The markup lives in TransactionChecklistForm.razor; the partial files hold the logic their names describe.
    ///     The class is intentionally not sealed: the FrontEnd <c>Checklist</c> control derives from it.
    /// </summary>
    [CLSCompliant(false)]
    public partial class TransactionChecklistForm : ComponentBase
    {
        /// <summary>
        ///     The TranId the current state was built for. A different TranId was a fresh WebForms page.
        /// </summary>
        private string currentTranId;

        public TransactionChecklistForm()
        {
        }

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        [Inject]
        private NavigationManager Navigation { get; set; }

        [Inject]
        private ILogger<TransactionChecklistForm> Logger { get; set; }

        /// <summary>
        ///     Initial (one-time) state. In WebForms these values were assigned when the child controls were first
        ///     created and then persisted across postbacks through ViewState; here they persist in component fields.
        /// </summary>
        protected override void OnInitialized()
        {
            this.AddSubtitle();
            this.AddMessageLabel();
            this.Navigation.LocationChanged += this.Navigation_LocationChanged;
        }

        /// <summary>
        ///     Ports CreateChildControls in the original order: AddHeader, AddButtons, AddWidthdrawDiv, AddEmailHidden and
        ///     AddScript (AddMessageLabel initializes once in OnInitialized). The elements are rendered by the .razor.
        /// </summary>
        protected override void OnParametersSet()
        {
            this.CreateChildControls();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            try
            {
                // Interactive rendering: the markup now exists in the DOM, so execute the registered script once per
                // circuit (static rendering emits it through the layout's RenderScripts()).
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the script could run; there is no page to bind to.
                return;
            }
            catch (JSException ex)
            {
                // A client-side script error only broke the script in WebForms, never the server-side page.
                this.Logger.LogWarning(ex, "Could not deliver the transaction checklist script.");
            }
            catch (TaskCanceledException ex)
            {
                this.Logger.LogWarning(ex, "Delivering the transaction checklist script timed out.");
            }

            // When the script was already delivered earlier in this circuit it has bound the previous elements;
            // re-apply its (idempotent) bindings to this markup. On the very first delivery the function does not
            // exist yet and the freshly injected script initializes itself.
            await this.ReinitializeClientScriptAsync().ConfigureAwait(true);
        }

        private void CreateChildControls()
        {
            string tranId = this.GetTranId();

            if (this.currentTranId != null && !this.currentTranId.Equals(tranId, StringComparison.Ordinal))
            {
                // Another transaction: reset the state a new WebForms page would have started with.
                this.AddSubtitle();
                this.AddMessageLabel();
                this.reasonText = null;
                this.reasonRequiredFailed = false;
            }

            this.currentTranId = tranId;

            this.AddHeader();
            this.AddButtons();
            this.AddWidthdrawDiv();
            this.AddEmailHidden();
            this.AddScript();
        }

        /// <summary>
        ///     A WebForms page was re-created on every request, so a different TranId in the query string produced a
        ///     different checklist. Blazor keeps the component alive across interactive navigation to the same page,
        ///     so the query-string-derived state is recomputed when the location changes.
        /// </summary>
        private void Navigation_LocationChanged(object sender, LocationChangedEventArgs e)
        {
            _ = this.InvokeAsync(() =>
            {
                if (this.disposed)
                {
                    return;
                }

                this.CreateChildControls();
                this.StateHasChanged();
            });
        }
    }
}
