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

using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Resources;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private const string ResetFormScript = "$('#form1').each(function(){this.reset();});";
        private const string ScrudFormResetKey = "ScrudFormReset";

        /// <summary>The inline styles of the message label, in insertion order (the Label's CssStyleCollection).</summary>
        private readonly List<KeyValuePair<string, string>> messageLabelStyles = new List<KeyValuePair<string, string>>();

        /// <summary>Set by <see cref="ResetForm" />; the form reset runs at the end of the server event.</summary>
        private bool resetFormRequested;

        private void DisplayError(MixERPException ex)
        {
            this.messageLabelCssClass = this.GetErrorCssClass();
            this.messageLabelId = "ScrudError";

            string message = ex.Message;

            if (!string.IsNullOrWhiteSpace(ex.DBConstraintName))
            {
                message = this.GetLocalizedErrorMessage(ex);
            }

            //Rendered as text (HTML-encoded).
            this.messageLabelText = message;
            this.AddMessageStyle("display", "block");
            this.AddMessageStyle("font-size", "16px;");
            this.AddMessageStyle("padding", "8px 0;");

            this.gridPanelAttributeStyle = "display:block;";
            this.formPanelStyle = "display:none;";

            Log.Warning("ScrudFactory: {Message}/{Exception}.", message, ex);
            this.ResetForm();
        }

        private string GetLocalizedErrorMessage(MixERPException ex)
        {
            try
            {
                return i18n.ResourceManager.GetString(this.GetResourceClassName(), ex.DBConstraintName);
            }
            catch (MissingManifestResourceException)
            {
                //swallow
            }

            return ex.Message;
        }

        private void DisplaySuccess()
        {
            this.messageLabelCssClass = this.GetSuccessCssClass();
            this.messageLabelText = Titles.TaskCompletedSuccessfully;
            this.AddMessageStyle("display", "block");

            this.gridPanelAttributeStyle = "display:block;";
            this.formPanelStyle = "display:none;";
            this.ResetForm();
        }

        /// <summary>
        ///     Formerly PageUtility.RegisterJavascript("ScrudFormReset", "$('#form1').each(function(){this.reset();});",
        ///     Page, true), a startup script of the (partial) postback response. The reset now runs through JS interop at
        ///     the end of the server event, before the refreshed update panel is rendered (see RunResetFormAsync).
        /// </summary>
        private void ResetForm()
        {
            this.resetFormRequested = true;
        }

        /// <summary>The CssStyleCollection.Add semantics: an existing key keeps its position and gets the new value.</summary>
        private void AddMessageStyle(string key, string value)
        {
            int index = this.messageLabelStyles.FindIndex(style => string.Equals(style.Key, key, StringComparison.OrdinalIgnoreCase));
            KeyValuePair<string, string> entry = new KeyValuePair<string, string>(key, value);

            if (index >= 0)
            {
                this.messageLabelStyles[index] = entry;
            }
            else
            {
                this.messageLabelStyles.Add(entry);
            }

            this.messageLabelStyle = string.Concat(this.messageLabelStyles.Select(style => style.Key + ":" + style.Value + ";"));
        }

        /// <summary>
        ///     The message label as created by AddUpdatePanel: no id, class, text or style. The FrontEnd disables
        ///     ViewState (enableViewState="false"), so the label started empty on every postback, and the "ScrudError"
        ///     id was never state-tracked.
        /// </summary>
        private void ResetMessage()
        {
            this.messageLabelId = null;
            this.messageLabelCssClass = null;
            this.messageLabelText = null;
            this.messageLabelStyle = null;
            this.messageLabelStyles.Clear();
        }
    }
}
