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
using MixERP.Net.WebControls.ScrudFactory.Helpers;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private const string ScrudFormScriptKey = "ScrudFormScript";

        //The static element ids, unchanged (the host uses clientIDMode="Static"; Scrud.js selects them).
        private const string CancelButtonId = "CancelButton";
        private const string FormGridViewId = "FormGridView";
        private const string FormPanelId = "FormPanel";
        private const string GridPanelId = "GridPanel";
        private const string OfficeCodeHiddenId = "OfficeCodeHidden";
        private const string TitleLabelId = "TitleLabel";
        private const string UserIdHiddenId = "UserIdHidden";

        /// <summary>
        ///     True when the ScrudFormScript key had already been registered in this circuit/request (by an earlier
        ///     ScrudForm instance) when this instance registered it. The script is then not delivered again, so the
        ///     per-instance variable block is re-evaluated after the first render (OnAfterRenderAsync).
        /// </summary>
        private bool scrudScriptAlreadyRegistered;

        private void AddScrudScript()
        {
            var script = ScrudJavascriptHelper.GetScript(this.Catalog, this.KeyColumn, this.CustomFormUrl, FormGridViewId, GridPanelId, UserIdHiddenId, OfficeCodeHiddenId, TitleLabelId, FormPanelId, CancelButtonId);

            this.scrudScriptAlreadyRegistered = this.Registry.IsStartupScriptRegistered(ScrudFormScriptKey);
            PageUtility.RegisterJavascript(ScrudFormScriptKey, script, this.Registry, true);
        }

        private string GetScrudScriptVariables()
        {
            return ScrudJavascriptHelper.GetVariables(this.Catalog, this.KeyColumn, this.CustomFormUrl, FormGridViewId, GridPanelId, UserIdHiddenId, OfficeCodeHiddenId, TitleLabelId, FormPanelId, CancelButtonId);
        }

        private void LoadScrudContainer()
        {
            this.AddTitle();
            this.AddRuler();
            this.AddDescription();
            this.CreateCommandPanels();
            this.CreateGridPanel();
            this.CreateFormPanel();
            this.AddUpdatePanel();
            this.AddScrudScript();
        }
    }
}
