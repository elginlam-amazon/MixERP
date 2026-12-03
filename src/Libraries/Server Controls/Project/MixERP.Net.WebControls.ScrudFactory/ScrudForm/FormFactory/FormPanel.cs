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

using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.ScrudFactory.Controls;
using System.Collections.Generic;
using System.Data;
using System.Threading;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private const string CancelButtonOnClientClick = "$('#FormPanel').hide(500); $('#GridPanel').show(500);";
        private const string SaveButtonId = "SaveButton";
        private const string SaveButtonOnClientClick = "return(scrudClientValidation());";
        private const string UseButtonId = "UseButton";
        private const string UseButtonOnClientClick = "scrudDispalyLoading();";

        //Render state of the former cancelButton / saveButton / useButton Buttons and the reset input.
        private bool cancelButtonCreated;
        private string cancelButtonCssClass;
        private string cancelButtonText;
        private string resetButtonCssClass;
        private string resetButtonValue;
        private bool saveButtonCreated;
        private string saveButtonCssClass;
        private string saveButtonText;
        private bool useButtonCreated;
        private string useButtonCssClass;
        private string useButtonText;

        //Render state of the former form / formPanel Panels.
        private bool formCreated;
        private string formCssClass;
        private bool formPanelCreated;
        private string formPanelCssClass;
        private string formPanelStyle;

        /// <summary>
        ///     The rows of the former formContainer Panel's <c>&lt;table role="scrud"&gt;</c>, rendered by
        ///     <see cref="ScrudFieldTable" />.
        /// </summary>
        private List<ScrudFormRow> formContainer;

        /// <summary>The former requiredFieldDetailsLiteral (raw HTML).</summary>
        private string requiredFieldDetailsLiteral;

        private void AddFormContainer()
        {
            this.formContainer = new List<ScrudFormRow>();
        }

        private void AddFormFooter()
        {
            //<table><tr><td class="label-cell"></td><td class="control-cell">…</td></tr></table>, rendered by ScrudForm.razor.
            this.useButtonCreated = false;

            if (this.IsModal())
            {
                this.useButtonCreated = true;
                this.useButtonText = Titles.Use;
                this.useButtonCssClass = this.GetButtonCssClass();
            }

            this.saveButtonCreated = true;
            this.saveButtonText = Titles.Save;
            this.saveButtonCssClass = this.GetSaveButtonCssClass();

            //CausesValidation = false.
            this.cancelButtonCreated = true;
            this.cancelButtonText = Titles.Cancel;
            this.cancelButtonCssClass = this.GetButtonCssClass();

            this.resetButtonValue = Titles.Reset;
            this.resetButtonCssClass = this.GetButtonCssClass();
        }

        private void AddFormHeader()
        {
            this.requiredFieldDetailsLiteral = @"<div class='form-description'>" + Titles.RequiredFieldDetails + @"</div>"; //Todo:parameterize css class
        }

        private void CreateFormPanel()
        {
            this.formPanelCreated = true;
            this.formPanelStyle = "display:none;";
            this.formPanelCssClass = this.GetFormPanelCssClass();

            this.formCreated = true;
            this.formCssClass = this.GetFormCssClass();

            this.AddFormHeader();
            this.AddFormContainer();
            this.AddFormFooter();
        }

        private void InitializeScrudControl()
        {
            using (DataTable table = new DataTable())
            {
                table.Locale = Thread.CurrentThread.CurrentCulture;
                this.LoadForm(this.formContainer, table);
            }
        }

        /// <summary>
        ///     True when the page was opened as a modal (<c>modal=1</c>). Formerly read the query string of
        ///     the current HTTP handler (Page); it is now read from the current location.
        /// </summary>
        private bool IsModal()
        {
            string modal = this.GetQueryStringValue("modal");

            if (modal != null)
            {
                if (modal.Equals("1"))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
