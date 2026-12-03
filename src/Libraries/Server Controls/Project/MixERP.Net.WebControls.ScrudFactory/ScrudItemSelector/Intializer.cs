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
using MixERP.Net.Entities.Public;
using MixERP.Net.WebControls.ScrudFactory.Data;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudItemSelector
    {
        private void Initialize(string catalog)
        {
            this.LoadParmeters(catalog);
            this.LoadGridView(catalog);
        }

        private void LoadGridView(string catalog)
        {
            if (string.IsNullOrWhiteSpace(this.GetSchema()))
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(this.GetView()))
            {
                return;
            }

            this.SetGridDataSource(FormHelper.GetTable(catalog, this.GetSchema(), this.GetView(), "", "", 10, "1"));
        }

        private void LoadParmeters(string catalog)
        {
            if (string.IsNullOrWhiteSpace(this.GetSchema()))
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(this.GetView()))
            {
                return;
            }

            // filterSelect.DataSource = TableHelper.GetColumns(...); DataTextField = DataValueField = "ColumnName".
            List<FilterItem> items = new List<FilterItem>();
            IEnumerable<DbPocoGetTableFunctionDefinitionResult> columns = TableHelper.GetColumns(catalog, this.GetSchema(), this.GetView());

            if (columns != null)
            {
                foreach (DbPocoGetTableFunctionDefinitionResult column in columns)
                {
                    items.Add(new FilterItem(column.ColumnName, column.ColumnName));
                }
            }

            this.filterItems.Clear();
            this.filterItems.AddRange(items);

            // filterSelect.DataBind() raised DataBound.
            this.FilterSelectDataBound();

            // A DropDownList without an explicit selection reports the first item as SelectedItem.
            this.selectedFilter = this.filterItems.Count > 0 ? this.filterItems[0].Value : null;
        }
    }
}
