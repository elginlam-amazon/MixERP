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
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        private const string ReadSelectedValuesScript =
            "(function(){var hidden=document.getElementById('SelectedValuesHidden');return hidden?hidden.value:'';})()";

        /// <summary>The value of the SelectedValuesHidden field (formerly HiddenField.Value posted back).</summary>
        private string selectedValuesHiddenValue;

        /// <summary>
        ///     Reads the hidden field written by the client script getSelectedItems(); this replaces the value that was
        ///     posted back with the form.
        /// </summary>
        private async Task<string> ReadSelectedValuesAsync()
        {
            try
            {
                this.selectedValuesHiddenValue = await this.JS.InvokeAsync<string>("eval", ReadSelectedValuesScript).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the last known value.
            }

            return this.selectedValuesHiddenValue;
        }

        private Collection<long> GetSelectedValues()
        {
            string selectedValues = this.selectedValuesHiddenValue;

            //Check if something was selected.
            if (string.IsNullOrWhiteSpace(selectedValues))
            {
                return new Collection<long>();
            }

            //Create a collection object to store the IDs.
            Collection<long> values = new Collection<long>();

            //Iterate through each value in the selected values
            //and determine if each value is a number.
            foreach (string value in selectedValues.Split(','))
            {
                //Parse the value to integer.
                int val = Conversion.TryCastInteger(value);

                if (val > 0)
                {
                    values.Add(val);
                }
            }

            return values;
        }
    }
}
