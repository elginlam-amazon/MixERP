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
using MixERP.Net.Common.Models;
using MixERP.Net.WebControls.Common;
using System;
using System.Collections.Generic;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private const string LastValueHiddenId = "LastValueHidden";

        /// <summary>
        ///     The grid (formerly the MixERPGridView child control). It is bound by the MixERPGrid engine and rendered
        ///     by ScrudForm.razor, so that the select column can carry its ItemStyle width (Common has no per-column
        ///     style).
        /// </summary>
        private MixERPGrid formGridView;

        /// <summary>The select TemplateField (HeaderText = "", ItemStyle.Width = 20).</summary>
        private MixERPGridColumn formGridViewSelectColumn;

        /// <summary>The style of the select column's data cells (TemplateField.ItemStyle.Width = 20).</summary>
        private const string SelectColumnItemStyle = "width:20px;";

        //The former formGridView Width and Attributes["style"].
        private Unit formGridViewWidth;
        private string formGridViewAttributeStyle;

        //Render state of the former gridPanel Panel.
        private bool gridPanelCreated;
        private string gridPanelCssClass;
        private Unit gridPanelWidth;

        /// <summary>The style attribute of the grid panel (Panel.Attributes["style"]).</summary>
        private string gridPanelAttributeStyle;

        //The former lastValueHiddenTextBox TextBox: <input name="LastValueHidden" type="text" id="LastValueHidden" style="display:none;;">.
        private bool lastValueHiddenCreated;
        private string lastValueHiddenText;
        private const string LastValueHiddenStyle = "display:none;;";

        private void AddGridView()
        {
            this.formGridView = new MixERPGrid();
            this.formGridView.ID = FormGridViewId;
            this.formGridView.GridLines = MixERPGridLines.None;

            this.formGridView.CssClass = this.GetGridViewCssClass();
            this.formGridView.RowCssClass = this.GetGridViewRowCssClass();
            this.formGridView.AlternatingRowCssClass = this.GetGridViewAlternateRowCssClass();
            this.formGridView.AutoGenerateColumns = true;
            this.formGridView.RowDataBound = this.FormGridView_RowDataBound;

            this.formGridViewSelectColumn = new MixERPGridColumn();
            this.formGridViewSelectColumn.HeaderText = String.Empty;

            this.formGridView.Columns = new List<MixERPGridColumn> { this.formGridViewSelectColumn };
        }

        private void AddLastValueHiddenField()
        {
            this.lastValueHiddenCreated = true;
            this.lastValueHiddenText = string.Empty;
        }

        private void CreateGridPanel()
        {
            this.gridPanelCreated = true;
            this.gridPanelCssClass = this.GetGridPanelCssClass();
            this.gridPanelWidth = this.GetGridPanelWidth();
            this.gridPanelAttributeStyle = null;

            if (!string.IsNullOrWhiteSpace(this.GetGridPanelStyle()))
            {
                this.gridPanelAttributeStyle = this.GetGridPanelStyle();
            }

            this.AddGridView();
            this.AddLastValueHiddenField();
        }

        /// <summary>
        ///     The rendered style of the grid panel. Like WebControl rendering, the style attribute comes first and the
        ///     Width (ControlStyle) is appended.
        /// </summary>
        private string GetGridPanelRenderStyle()
        {
            return ComposeStyle(this.gridPanelAttributeStyle, this.gridPanelWidth);
        }

        /// <summary>
        ///     The rendered style of the grid table: the "white-space: nowrap;" attribute style, the Width, then the
        ///     table style of the grid (border-collapse).
        /// </summary>
        private string GetFormGridViewRenderStyle()
        {
            string style = ComposeStyle(this.formGridViewAttributeStyle, this.formGridViewWidth);

            if (this.formGridView != null)
            {
                style += this.formGridView.GetTableStyle();
            }

            return style;
        }

        private static string ComposeStyle(string attributeStyle, Unit width)
        {
            string style = attributeStyle ?? string.Empty;

            if (!width.IsEmpty)
            {
                if (style.Length > 0 && !style.EndsWith(";", StringComparison.Ordinal))
                {
                    style += ";";
                }

                style += "width:" + width + ";";
            }

            return style;
        }

        private string GetGridPanelStyle()
        {
            if (this.GridPanelWidth.Value.Equals(0))
            {
                string style = Conversion.TryCastString(DbConfig.GetScrudParameter(this.Catalog, "GridPanelStyle"));
                return style;
            }

            return this.GridPanelStyle;
        }

        private Unit GetGridPanelWidth()
        {
            if (this.GridPanelWidth.Value.Equals(0))
            {
                Unit width = Conversion.TryCastUnit(DbConfig.GetScrudParameter(this.Catalog, "GridPanelDefaultWidth"));
                return width;
            }

            return this.GridPanelWidth;
        }
    }
}
