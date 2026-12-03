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

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        /// <summary>
        ///     The value of the grid radio that was checked when the current server event started (the posted
        ///     HtmlInputRadioButton state). The radios are rendered checked when their value equals it, so the selection
        ///     survives the update-panel refresh exactly like the posted radio did. Cleared by a re-bind of the grid
        ///     and by <see cref="ClearSelectedValueAsync" />.
        /// </summary>
        private string selectedRadioValue;

        /// <summary>
        ///     Formerly ClearSelectedValue(): unchecks the selected grid radio. The radios are rendered unchecked after
        ///     the update-panel refresh; scrudClearSelectedRadio() unchecks them in the current DOM right away.
        /// </summary>
        private async Task ClearSelectedValueAsync()
        {
            this.selectedRadioValue = null;
            await this.InvokeScriptVoidAsync("scrudClearSelectedRadio").ConfigureAwait(true);
        }

        /// <summary>
        ///     Formerly GetSelectedValue(): the value of the checked grid radio, or an empty string. The browser DOM is
        ///     the source of truth, as the posted form was (scrudGetSelectedRadioValue() in Scrud.js).
        /// </summary>
        private async Task<string> GetSelectedValueAsync()
        {
            string value = await this.InvokeScriptAsync<string>("scrudGetSelectedRadioValue").ConfigureAwait(true);
            return value ?? string.Empty;
        }
    }
}
