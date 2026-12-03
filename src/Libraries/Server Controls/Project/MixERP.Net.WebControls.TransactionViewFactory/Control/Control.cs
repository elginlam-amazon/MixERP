using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState;
using MixERP.Net.Common;
using MixERP.Net.Entities;
using MixERP.Net.WebControls.Common.Helpers;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    /// <summary>
    ///     Journal transaction view (formerly a WebForms CompositeControl). Usage:
    ///     <c>&lt;TransactionView Text="..." Catalog="@catalog" OfficeId="@officeId" UserId="@userId" DisplayFlagButton="true" ... /&gt;</c>.
    ///     The markup (the former CreateChildControls output) is in TransactionView.razor.
    /// </summary>
    public sealed partial class TransactionView : ComponentBase
    {
        private string datesSignature;
        private string defaultsSignature;
        private string loadedSignature;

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
        ///     Ports CreateChildControls: the DateTextBox OfficeId setters initialized the filter dates, SetDefaultValues
        ///     copied the filter parameters into the inputs and BindGrid loaded the grid. Each step runs on the first
        ///     parameter set and again only when the parameters it depends on change, never on a plain re-render, which
        ///     would discard the user's filter input (in WebForms the posted values won over the defaults).
        /// </summary>
        protected override void OnParametersSet()
        {
            string dates = string.Join("|", this.Catalog, this.OfficeId.ToString(CultureInfo.InvariantCulture),
                this.DateFromFromFrequencyType.ToString(), this.DateToFrequencyType.ToString());

            bool changed = false;

            if (!string.Equals(dates, this.datesSignature, StringComparison.Ordinal))
            {
                this.datesSignature = dates;
                this.InitializeDates();
                changed = true;
            }

            string defaults = string.Join("|", this.TranId.ToString(CultureInfo.InvariantCulture), this.TranCode, this.Book, this.ReferenceNumber,
                this.StatementReference, this.PostedBy, this.OfficeName, this.Status, this.VerifiedBy, this.Reason);

            if (!string.Equals(defaults, this.defaultsSignature, StringComparison.Ordinal))
            {
                this.defaultsSignature = defaults;
                this.SetDefaultValues();
                changed = true;
            }

            string signature = string.Join("|", this.Catalog, this.OfficeId.ToString(CultureInfo.InvariantCulture),
                this.UserId.ToString(CultureInfo.InvariantCulture));

            if (!string.Equals(signature, this.loadedSignature, StringComparison.Ordinal))
            {
                this.loadedSignature = signature;
                changed = true;
            }

            if (changed)
            {
                this.BindGrid();
            }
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
        ///     (nothing when the office id is 0). Computing it here lets the first BindGrid use the same dates.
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

            this.dateFromText = GetFrequencyDate(dates, this.DateFromFromFrequencyType).ToShortDateString();
            this.dateToText = GetFrequencyDate(dates, this.DateToFrequencyType).ToShortDateString();
        }

        /// <summary>The same Mode → date mapping the DateTextBox uses (Today when no other mode matches).</summary>
        private static DateTime GetFrequencyDate(FrequencyDates model, FrequencyType mode)
        {
            switch (mode)
            {
                case FrequencyType.MonthStartDate:
                    return model.MonthStartDate;
                case FrequencyType.MonthEndDate:
                    return model.MonthEndDate;
                case FrequencyType.QuarterStartDate:
                    return model.QuarterStartDate;
                case FrequencyType.QuarterEndDate:
                    return model.QuarterEndDate;
                case FrequencyType.HalfStartDate:
                    return model.FiscalHalfStartDate;
                case FrequencyType.HalfEndDate:
                    return model.FiscalHalfEndDate;
                case FrequencyType.FiscalYearStartDate:
                    return model.FiscalYearStartDate;
                case FrequencyType.FiscalYearEndDate:
                    return model.FiscalYearEndDate;
                default:
                    return model.Today;
            }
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
