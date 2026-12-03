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
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        /// <summary>OnClientClick of the merge and return buttons.</summary>
        private const string SelectedItemsGuardScript = "if(!getSelectedItems()){return false;};";

        /// <summary>
        ///     The sequence a WebForms submit button went through before its Click handler: the OnClientClick script
        ///     (returning false cancelled the postback), the client validators (CausesValidation), then the postback
        ///     itself, which re-created the error label empty, posted the hidden field and re-loaded the grid.
        /// </summary>
        /// <returns>False when the action was cancelled.</returns>
        private async Task<bool> BeginPostBackAsync(string onClientClick)
        {
            if (!await this.RunClientClickAsync(onClientClick).ConfigureAwait(true))
            {
                return false;
            }

            if (!await this.ValidateDatesAsync().ConfigureAwait(true))
            {
                return false;
            }

            this.ClearErrorLabel();
            await this.ReadSelectedValuesAsync().ConfigureAwait(true);

            // CreateChildControls ran on every postback and re-loaded the grid with the posted filter values before
            // the Click handler ran.
            this.LoadGridView();
            return true;
        }

        /// <summary>
        ///     Evaluates an OnClientClick script as a function body in the browser.
        /// </summary>
        /// <returns>False only when the script returned false (postback cancelled), otherwise true.</returns>
        private async Task<bool> RunClientClickAsync(string onClientClick)
        {
            if (string.IsNullOrWhiteSpace(onClientClick))
            {
                return true;
            }

            try
            {
                JsonElement result = await this.JS.InvokeAsync<JsonElement>("eval", "(function(){" + onClientClick + "})()").ConfigureAwait(true);
                return result.ValueKind != JsonValueKind.False;
            }
            catch (JSDisconnectedException)
            {
                // No browser to run the guard in: treat as cancelled.
                return false;
            }
            catch (JSException)
            {
                // An exception thrown by an inline onclick handler did not cancel the WebForms postback.
                return true;
            }
        }
    }
}
