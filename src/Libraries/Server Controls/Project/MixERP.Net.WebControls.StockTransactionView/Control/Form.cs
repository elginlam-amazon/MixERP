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

using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        private const string ReadDatesScript =
            "(function(){function v(id){var e=document.getElementById(id);return e?e.value:null;}return [v('DateFromDateTextBox'),v('DateToDateTextBox')];})()";

        /// <summary>
        ///     Client-side validation of the filter form (CausesValidation of the submit buttons): the required-field
        ///     and compare validators of both date text boxes. Both are evaluated so that both messages show.
        /// </summary>
        private async Task<bool> ValidateDatesAsync()
        {
            await this.ReadDatesAsync().ConfigureAwait(true);

            bool dateFromValid = this.dateFromDateTextBox == null || await this.dateFromDateTextBox.ValidateAsync().ConfigureAwait(true);
            bool dateToValid = this.dateToDateTextBox == null || await this.dateToDateTextBox.ValidateAsync().ConfigureAwait(true);

            return dateFromValid && dateToValid;
        }

        /// <summary>
        ///     A postback always carried the current input values. The jQuery UI date picker and the ".date" keyboard
        ///     shortcuts set the input value through jQuery, which raises no native change event, so the bound text can
        ///     be stale: read both date inputs from the page and push changed values into the date text boxes before
        ///     they are validated and used as filters.
        /// </summary>
        private async Task ReadDatesAsync()
        {
            string[] values;

            try
            {
                values = await this.JS.InvokeAsync<string[]>("eval", ReadDatesScript).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the bound values.
                return;
            }

            if (values == null || values.Length < 2)
            {
                return;
            }

            bool changed = false;

            if (values[0] != null && !string.Equals(values[0], this.dateFromText, System.StringComparison.Ordinal))
            {
                this.dateFromText = values[0];
                changed = true;
            }

            if (values[1] != null && !string.Equals(values[1], this.dateToText, System.StringComparison.Ordinal))
            {
                this.dateToText = values[1];
                changed = true;
            }

            if (changed)
            {
                // Re-render now so the DateTextBox components receive the new Text before they validate it.
                await this.InvokeAsync(this.StateHasChanged).ConfigureAwait(true);
                await Task.Yield();
            }
        }
    }
}
