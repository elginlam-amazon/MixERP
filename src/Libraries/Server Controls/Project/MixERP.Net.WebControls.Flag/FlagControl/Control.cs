using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.WebControls.Flag.Data;

namespace MixERP.Net.WebControls.Flag
{
    /// <summary>
    ///     Flag pop-under panel. Usage:
    ///     <c>&lt;FlagControl ID="FlagPopUnder" AssociatedControlId="FlagButton" CssClass="ui form segment initially hidden"
    ///     OnClientClick="return getSelectedItems();" Catalog="@catalog" Updated="Flag_Updated" /&gt;</c>.
    ///     The host must render it in an interactive render mode so the Update button can raise <see cref="Updated" />.
    /// </summary>
    public sealed partial class FlagControl : ComponentBase
    {
        private string boundCatalog;

        /// <summary>
        ///     Parameterless constructor used by the Blazor renderer.
        /// </summary>
        public FlagControl()
        {
        }

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        /// <summary>
        ///     Ports CreateChildControls: binds the flag type drop-down list (part of Initialize) and then
        ///     registers the pop-under script (AddScript), in the original order. The markup produced by
        ///     Initialize is rendered by FlagControl.razor.
        /// </summary>
        protected override void OnParametersSet()
        {
            this.BindFlagTypeDropDownList();
            this.AddScript();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            try
            {
                // Interactive rendering: the markup now exists in the DOM, so execute the registered scripts once
                // (static rendering emits them through the layout's RenderScripts()).
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);

                // The "flag" script is delivered once per circuit. When this component is mounted again (interactive
                // navigation to another page with a flag panel), the earlier delivery bound the previous elements,
                // so bind the new elements with the same script.
                if (this.scriptRegisteredByEarlierMount)
                {
                    await this.JS.InvokeVoidAsync("eval", this.GetScript()).ConfigureAwait(true);
                }
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
        }

        private void BindFlagTypeDropDownList()
        {
            if (this.flagTypes == null || !string.Equals(this.boundCatalog, this.Catalog, StringComparison.Ordinal))
            {
                // DataSource = FlagType.GetFlagTypes(Catalog); DataTextField = FlagTypeName; DataValueField = FlagTypeId.
                this.flagTypes = FlagType.GetFlagTypes(this.Catalog).ToList();
                this.boundCatalog = this.Catalog;
            }

            // A DropDownList without an explicit selection reports the first item's value as SelectedValue.
            List<string> values = this.flagTypes.Select(t => t.FlagTypeId.ToString(CultureInfo.InvariantCulture)).ToList();

            if (this.selectedFlagTypeValue == null || !values.Contains(this.selectedFlagTypeValue))
            {
                this.selectedFlagTypeValue = values.FirstOrDefault() ?? string.Empty;
            }
        }

        private string GetCloseScript()
        {
            return string.Format(CultureInfo.InvariantCulture, "$('#{0}').toggle(500);", this.ID);
        }
    }
}
