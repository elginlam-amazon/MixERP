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

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace MixERP.Net.Core.Modules.Sales.Widgets
{
    /// <summary>
    ///     Renders the hidden table a dashboard widget used to emit through a plain (non MixERP) asp:GridView, which
    ///     the chart scripts (prepareChart / preparePieChart) parse and remove.
    /// </summary>
    public partial class HiddenGridViewTable : ComponentBase
    {
        /// <summary>The GridView ID (the element id the chart script looks up).</summary>
        [Parameter]
        public string Id { get; set; }

        /// <summary>The BoundField HeaderText values (or the column names for AutoGenerateColumns).</summary>
        [Parameter]
        public IList<string> Headers { get; set; } = new List<string>();

        /// <summary>The cell texts of each data row; null when the data source was null.</summary>
        [Parameter]
        public IList<string[]> Rows { get; set; }

        /// <summary>
        ///     The text BoundField rendered for a data value without DataFormatString: null/DBNull → empty
        ///     (NullDisplayText), otherwise the value's ToString() in the current culture.
        /// </summary>
        public static string GetCellText(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            return Convert.ToString(value, CultureInfo.CurrentCulture);
        }

        /// <summary>
        ///     Rows of a DataTable bound to explicit BoundFields (DataField lookup is case-insensitive, as DataRowView
        ///     property descriptors were).
        /// </summary>
        public static IList<string[]> GetRows(DataTable table, params string[] dataFields)
        {
            if (table == null)
            {
                return null;
            }

            List<string[]> rows = new List<string[]>();

            foreach (DataRow row in table.Rows)
            {
                string[] cells = new string[dataFields.Length];

                for (int i = 0; i < dataFields.Length; i++)
                {
                    cells[i] = GetCellText(row[GetColumn(table, dataFields[i])]);
                }

                rows.Add(cells);
            }

            return rows;
        }

        /// <summary>The rows of a DataTable bound with AutoGenerateColumns=True (every column, in order).</summary>
        public static IList<string[]> GetRows(DataTable table)
        {
            if (table == null)
            {
                return null;
            }

            List<string[]> rows = new List<string[]>();

            foreach (DataRow row in table.Rows)
            {
                string[] cells = new string[table.Columns.Count];

                for (int i = 0; i < table.Columns.Count; i++)
                {
                    cells[i] = GetCellText(row[i]);
                }

                rows.Add(cells);
            }

            return rows;
        }

        /// <summary>The column names of a DataTable (AutoGenerateColumns header texts).</summary>
        public static IList<string> GetColumnNames(DataTable table)
        {
            List<string> names = new List<string>();

            if (table == null)
            {
                return names;
            }

            foreach (DataColumn column in table.Columns)
            {
                names.Add(column.ColumnName);
            }

            return names;
        }

        private static DataColumn GetColumn(DataTable table, string dataField)
        {
            DataColumn column = table.Columns[dataField];

            if (column == null)
            {
                // GridView threw HttpException "A field or property with the name '...' was not found on the selected data source."
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "A field or property with the name '{0}' was not found on the selected data source.", dataField));
            }

            return column;
        }
    }
}
