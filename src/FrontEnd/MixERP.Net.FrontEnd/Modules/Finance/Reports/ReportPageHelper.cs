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
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState;
using MixERP.Net.Entities;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.Common.Helpers;
using Newtonsoft.Json;

namespace MixERP.Net.Core.Modules.Finance.Reports
{
    /// <summary>
    ///     Helpers shared by the interactive financial statement pages (AccountStatement, BalanceSheet, CashFlow,
    ///     ProfitAndLossAccount, RetainedEarnings, TrialBalance). They replace WebForms infrastructure the code-behinds
    ///     relied on: the DateTextBox OfficeId/Mode setters, GridViewHelper.AddDataBoundControl on a GridView, the
    ///     Request.QueryString collection and the posted form values.
    /// </summary>
    internal static class ReportPageHelper
    {
        /// <summary>
        ///     The text a WebForms DateTextBox received from its OfficeId/Mode setters (DateTextBox.InitializeDate):
        ///     the office's frequency date for the mode, as ToShortDateString(). Empty when officeId is 0.
        ///     The setters ran when the control was created, so OnControlLoad could bind with these dates before the
        ///     first render; the Blazor DateTextBox only raises them after its own parameters are set.
        /// </summary>
        internal static string GetFrequencyDateText(string catalog, int officeId, FrequencyType mode)
        {
            if (officeId.Equals(0))
            {
                return string.Empty;
            }

            FrequencyDates model = DatePersister.GetFrequencyDates(catalog, officeId);

            if (model == null)
            {
                return string.Empty;
            }

            DateTime date = model.Today;

            switch (mode)
            {
                case FrequencyType.MonthStartDate:
                    date = model.MonthStartDate;
                    break;
                case FrequencyType.MonthEndDate:
                    date = model.MonthEndDate;
                    break;
                case FrequencyType.QuarterStartDate:
                    date = model.QuarterStartDate;
                    break;
                case FrequencyType.QuarterEndDate:
                    date = model.QuarterEndDate;
                    break;
                case FrequencyType.HalfStartDate:
                    date = model.FiscalHalfStartDate;
                    break;
                case FrequencyType.HalfEndDate:
                    date = model.FiscalHalfEndDate;
                    break;
                case FrequencyType.FiscalYearStartDate:
                    date = model.FiscalYearStartDate;
                    break;
                case FrequencyType.FiscalYearEndDate:
                    date = model.FiscalYearEndDate;
                    break;
            }

            return date.ToShortDateString();
        }

        /// <summary>
        ///     GridViewHelper.AddDataBoundControl(GridView, ...) for a MixERPGridView column list: a BoundField with the
        ///     header text, data field, format string and (alignRight) "text right" header/item CSS classes.
        /// </summary>
        internal static void AddDataBoundControl(IList<MixERPGridColumn> grid, string dataField, string headerText, string dataFormatString = "", bool alignRight = false)
        {
            if (grid == null)
            {
                return;
            }

            MixERPGridColumn field = new MixERPGridColumn();
            field.DataField = dataField;
            field.HeaderText = headerText;
            field.DataFormatString = dataFormatString;

            if (alignRight)
            {
                field.HeaderCssClass = "text right";
                field.ItemCssClass = "text right";
            }

            grid.Add(field);
        }

        /// <summary>
        ///     this.Request.QueryString["X"]: the raw query value (null when missing). NavigationManager.Uri is
        ///     available both in prerendering and in the circuit.
        /// </summary>
        internal static string GetQueryValue(NavigationManager navigation, string key)
        {
            if (navigation == null)
            {
                return null;
            }

            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(new Uri(navigation.Uri).Query);
            return query.TryGetValue(key, out StringValues value) ? value.ToString() : null;
        }

        /// <summary>
        ///     A WebForms postback carried the current value of every input. The jQuery UI date pickers, the cascading
        ///     account select, the check box scripts and getSelectedItems() write the inputs through jQuery, which raises
        ///     no native event Blazor binds to, so the server handlers read the current values at event time.
        ///     Returns one value per id (null when the element does not exist), or null when there is no browser.
        /// </summary>
        internal static async Task<string[]> ReadValuesAsync(IJSRuntime js, params string[] ids)
        {
            if (js == null || ids == null || ids.Length.Equals(0))
            {
                return null;
            }

            string script = "(function(ids){return ids.map(function(id){var e=document.getElementById(id);return e?e.value:null;});})(" +
                            JsonConvert.SerializeObject(ids) + ")";

            string[] values;

            try
            {
                values = await js.InvokeAsync<string[]>("eval", script).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the bound values.
                return null;
            }

            if (values == null || values.Length < ids.Length)
            {
                return null;
            }

            return values;
        }

        /// <summary>
        ///     Invokes a global page function (the page script's grid decoration, which the WebForms page ran on
        ///     document ready after every postback). Missing functions and closed circuits are ignored.
        /// </summary>
        internal static async Task InvokePageFunctionAsync(IJSRuntime js, string functionName, params object[] args)
        {
            if (js == null || string.IsNullOrWhiteSpace(functionName))
            {
                return;
            }

            string arguments = string.Join(",", (args ?? new object[0]).Select(a => JsonConvert.SerializeObject(a)));
            string script = string.Format(CultureInfo.InvariantCulture,
                "(function(){{if(typeof window['{0}']==='function'){{window['{0}']({1});}}}})()", functionName, arguments);

            try
            {
                await js.InvokeVoidAsync("eval", script).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit closed before the script could run; there is no page to decorate.
            }
        }
    }
}
