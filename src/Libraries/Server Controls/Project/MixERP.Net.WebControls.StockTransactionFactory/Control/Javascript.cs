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

using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Entities;
using Newtonsoft.Json;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        // Embedded with this manifest name (see the .csproj LogicalName) and served by MixERP.Net.Common's
        // MapCommonEmbeddedScripts() endpoint (replaces [assembly: WebResource] + WebResource.axd).
        private const string ScriptResource = "MixERP.Net.WebControls.StockTransactionFactory.Includes.Script.StockTransactionForm.js";
        private const string ScriptKey = "StockTransactionForm";
        private const string ScriptVarsKey = "StockTransactionForm_Vars";

        /// <summary>
        ///     True when the script had already been delivered in this circuit (a previous form) before this
        ///     instance registered it, so it must be executed again for the new markup.
        /// </summary>
        private bool reexecuteScript;

        /// <summary>
        ///     The variables script of this form (isSales, tranBook, verifyStock).
        /// </summary>
        private string scriptVars;

        private void RegisterJavascript()
        {
            string isSales = (this.Book.Equals(TranBook.Sales)) ? "true" : "false";
            string tranBook = this.GetTranBook();
            string verifyStock = (this.VerifyStock) ? "true" : "false";

            string js = string.Empty;
            js += JSUtility.GetVar("isSales", isSales, false);
            js += JSUtility.GetVar("tranBook", tranBook);
            js += JSUtility.GetVar("verifyStock", verifyStock, false);

            this.scriptVars = js;
            PageUtility.RegisterJavascript(ScriptVarsKey, js, this.Registry, true);
        }

        public string GetTranBook()
        {
            if (this.Book == TranBook.Sales)
            {
                return "Sales";
            }

            return "Purchase";
        }

        private void AddJavascript()
        {
            this.reexecuteScript = this.Registry.IsStartupScriptRegistered(ScriptKey);
            JSUtility.AddJSReference(this.Registry, ScriptResource, ScriptKey, typeof(StockTransactionForm));
        }

        /// <summary>
        ///     Script that re-declares this form's variables and then loads StockTransactionForm.js again with a
        ///     fresh &lt;script src&gt;, so the top-level element bindings attach to the newly rendered markup.
        /// </summary>
        private string GetReexecuteScript()
        {
            string url = JSUtility.GetEmbeddedScriptUrl(ScriptResource, typeof(StockTransactionForm));

            return "(0, eval)(" + JsonConvert.SerializeObject(this.scriptVars ?? string.Empty) + ");" +
                   "(function(u){var s=document.createElement('script');s.type='text/javascript';s.src=u;document.body.appendChild(s);})(" +
                   JsonConvert.SerializeObject(url) + ");";
        }
    }
}
