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

using System.Collections.Generic;
using System.Data;
using MixERP.Net.Common.Models;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.ScrudFactory.Helpers;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudItemSelector
    {
        /// <summary>
        ///     The GridView "style" attribute ("white-space: nowrap;") merged with the GridView's own
        ///     "border-collapse:collapse;", as WebForms rendered it.
        /// </summary>
        private const string SearchGridViewStyle = "white-space: nowrap;border-collapse:collapse;";

        private readonly List<FilterItem> filterItems = new List<FilterItem>();
        private string selectedFilter;
        private string filterText;

        private string topPanelCssClass;
        private string filterDropDownListCssClass;
        private string filterTextBoxCssClass;
        private string goButtonCssClass;
        private string goButtonStyle;
        private string goButtonText;

        private string gridPanelCssClass;
        private string gridPanelStyle;
        private string gridPanelPadding;

        private string searchGridViewCssClass;
        private string searchGridViewRowCssClass;
        private string searchGridViewAlternatingRowCssClass;
        private IList<MixERPGridColumn> searchGridViewColumns;
        private DataTable searchGridViewDataSource;
        private bool searchGridViewBound;
        private ScrudItemSelectorSelectTemplate selectTemplate;
        private string selectTemplateCatalog;

        private MixERPGridColumn GetSelectColumnTemplateField()
        {
            if (this.selectTemplate != null)
            {
                this.selectTemplate.Dispose();
            }

            this.selectTemplate = new ScrudItemSelectorSelectTemplate(this.Catalog);

            var selectTemplateField = new MixERPGridColumn();
            selectTemplateField.HeaderText = Titles.Select;
            selectTemplateField.CellTemplate = this.selectTemplate.GetCellTemplate();

            return selectTemplateField;
        }

        private void LoadGridPanel()
        {
            // gridPanel.ID = "GridPanel" (markup); CssClass; style "overflow:auto"; the bogus padding="4px" attribute.
            this.gridPanelCssClass = NullIfEmpty(this.GridPanelCssClass);
            this.gridPanelPadding = "4px";

            Unit height = Unit.Empty;

            if (this.GridPanelHeight.Value > 0)
            {
                height = this.GridPanelHeight;
            }

            // Original quirk kept verbatim: GridPanelWidth sets the HEIGHT of the grid panel.
            if (this.GridPanelWidth.Value > 0)
            {
                height = this.GridPanelWidth;
            }

            this.gridPanelStyle = "overflow:auto;";

            if (!height.IsEmpty)
            {
                this.gridPanelStyle += "height:" + height + ";";
            }

            // searchGridView: ID "SearchGridView", style "white-space: nowrap;", GridLines.None, AutoGenerateColumns,
            // RowDataBound (markup). PagerStyle.CssClass (GridViewPagerCssClass) had no effect: there is no pager.
            this.searchGridViewCssClass = this.GridViewCssClass ?? string.Empty;
            this.searchGridViewRowCssClass = this.GridViewRowCssClass;
            this.searchGridViewAlternatingRowCssClass = this.GridViewAlternateRowCssClass;

            // The column list keeps its identity across renders so the grid only rebinds when the data changes.
            if (this.searchGridViewColumns == null || this.selectTemplate == null ||
                !string.Equals(this.selectTemplateCatalog, this.Catalog, System.StringComparison.Ordinal))
            {
                this.selectTemplateCatalog = this.Catalog;
                this.searchGridViewColumns = new List<MixERPGridColumn> { this.GetSelectColumnTemplateField() };
            }
        }

        private void LoadItemSelector()
        {
            this.LoadTopPanel();
            this.LoadGridPanel();
        }

        private void LoadTopPanel()
        {
            this.topPanelCssClass = NullIfEmpty(this.TopPanelCssClass);

            // <div class="ui small form"><div class="inline fields"> (markup)
            this.filterDropDownListCssClass = NullIfEmpty(this.FilterDropDownListCssClass);
            this.filterTextBoxCssClass = NullIfEmpty(this.FilterTextBoxCssClass);

            this.goButtonCssClass = NullIfEmpty(this.ButtonCssClass);

            string style = string.Empty;

            if (this.ButtonHeight.Value > 0)
            {
                style += "height:" + this.ButtonHeight + ";";
            }

            if (this.ButtonWidth.Value > 0)
            {
                style += "width:" + this.ButtonWidth + ";";
            }

            this.goButtonStyle = NullIfEmpty(style);
            this.goButtonText = Titles.Go;
        }

        /// <summary>WebControls did not render empty class/style attributes.</summary>
        private static string NullIfEmpty(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }

        /// <summary>An item of the filter drop-down list (formerly ListItem).</summary>
        private sealed class FilterItem
        {
            public FilterItem(string text, string value)
            {
                this.Text = text ?? string.Empty;
                this.Value = value ?? this.Text;
            }

            public string Text { get; set; }

            public string Value { get; private set; }
        }
    }
}
