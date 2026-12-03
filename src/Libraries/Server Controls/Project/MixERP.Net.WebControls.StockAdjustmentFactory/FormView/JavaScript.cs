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

using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.StockAdjustmentFactory
{
    public partial class FormView
    {
        private const string ScriptResourceName = "MixERP.Net.WebControls.StockAdjustmentFactory.FormView.js";
        private const string InlineScriptKey = "StockAdjustmentFormViewInlineScript";
        private const string ScriptKey = "FormView";

        /// <summary>
        ///     True when an earlier FormView already registered the inline variables with this (circuit-scoped)
        ///     registry, so the registry ignores this instance's registration and will not run it again.
        /// </summary>
        private bool inlineScriptRegisteredEarlier;

        /// <summary>
        ///     True when an earlier FormView already registered FormView.js with this registry.
        /// </summary>
        private bool javascriptRegisteredEarlier;

        private string GetInlineScript()
        {
            string script = string.Empty;

            script += JSUtility.GetVar("storeServiceUrl", this.StoreServiceUrl);
            script += JSUtility.GetVar("shippingCompanyServiceUrl", this.ShippingCompanyServiceUrl);
            script += JSUtility.GetVar("itemServiceUrl", this.ItemServiceUrl);
            script += JSUtility.GetVar("unitServiceUrl", this.UnitServiceUrl);
            script += JSUtility.GetVar("itemPopupUrl", this.ItemPopupUrl);
            script += JSUtility.GetVar("itemIdQuerySericeUrl", this.ItemIdQuerySericeUrl);
            script += JSUtility.GetVar("validateSides", this.ValidateSides.ToString().ToLower(CultureInfo.InvariantCulture));

            return script;
        }

        private void AddInlineScript()
        {
            this.inlineScriptRegisteredEarlier = this.Registry.IsStartupScriptRegistered(InlineScriptKey);
            PageUtility.RegisterJavascript(InlineScriptKey, this.GetInlineScript(), this.Registry, true);
        }

        private void AddJavascript()
        {
            // FormView.js is an embedded resource served by MapCommonEmbeddedScripts()
            // (replaces [assembly: WebResource] + WebResource.axd).
            this.javascriptRegisteredEarlier = this.Registry.IsStartupScriptRegistered(ScriptKey);
            JSUtility.AddJSReference(this.Registry, ScriptResourceName, ScriptKey, typeof(FormView));
        }

        /// <summary>
        ///     In WebForms every page load ran both scripts afresh. A Blazor Server circuit keeps one registry for
        ///     its lifetime and ignores a second registration of a key, so when this FormView was not the first one
        ///     in the circuit, its own variables (with this instance's parameter values) and FormView.js are
        ///     executed here, in the same order, against the markup this instance has just rendered.
        /// </summary>
        private async Task RunScriptsForThisInstanceAsync()
        {
            if (this.inlineScriptRegisteredEarlier)
            {
                await this.InjectScriptAsync("<script type=\"text/javascript\">" + this.GetInlineScript() + "</script>").ConfigureAwait(true);
            }

            if (this.javascriptRegisteredEarlier)
            {
                string url = JSUtility.GetEmbeddedScriptUrl(ScriptResourceName, typeof(FormView));
                await this.InjectScriptAsync("<script type='text/javascript' src='" + url + "'></script>").ConfigureAwait(true);
            }
        }

        private async Task InjectScriptAsync(string markup)
        {
            // Same injection as ClientPageRegistry.FlushAsync: parsing the markup into a DOM fragment makes both
            // inline <script> blocks and <script src> references execute.
            string encodedMarkup = JsonSerializer.Serialize(markup);
            string injector = "(function(m){document.body.appendChild(document.createRange().createContextualFragment(m));})(" + encodedMarkup + ");";
            await this.JS.InvokeVoidAsync("eval", injector).ConfigureAwait(true);
        }
    }
}
