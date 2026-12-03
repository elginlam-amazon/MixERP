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
using System.Threading.Tasks;
using Microsoft.JSInterop;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        private const string ScriptResourceName = "MixERP.Net.WebControls.StockTransactionViewFactory.StockTransactionView.js";
        private const string ScriptKey = "StockTransactionView";

        /// <summary>Binds the print button, row selection and flag colours of the current grid DOM (StockTransactionView.js).</summary>
        private const string InitializeScript = "if (typeof stockTransactionViewInit === 'function') { stockTransactionViewInit(); }";

        private bool scriptRegistrationChecked;
        private bool scriptRegisteredByEarlierMount;

        /// <summary>
        ///     Registers the embedded StockTransactionView.js, served by Common's <c>MapCommonEmbeddedScripts()</c>
        ///     endpoint (formerly WebResource.axd).
        /// </summary>
        private void AddJavascript()
        {
            if (!this.scriptRegistrationChecked)
            {
                // The registry keeps the key for the whole circuit, so a registration that exists before this
                // instance registers means an earlier mount already delivered the script for other elements.
                this.scriptRegisteredByEarlierMount = this.Registry.IsStartupScriptRegistered(ScriptKey);
                this.scriptRegistrationChecked = true;
            }

            JSUtility.AddJSReference(this.Registry, ScriptResourceName, ScriptKey, typeof(StockTransactionView));
        }

        private async Task InitializeClientScriptAsync()
        {
            await this.JS.InvokeVoidAsync("eval", InitializeScript).ConfigureAwait(true);
        }
    }
}
