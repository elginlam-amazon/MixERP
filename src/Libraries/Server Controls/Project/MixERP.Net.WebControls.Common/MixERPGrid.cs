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
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using MixERP.Net.Common;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.Common
{
    /// <summary>
    ///     Data binding and formatting engine of <see cref="MixERPGridView" />. It ports the behaviour of the
    ///     original WebForms MixERPGridView (a GridView subclass): auto-generated columns, per-type cell
    ///     formatting, the empty data row and the header row moved into &lt;thead&gt;. It can also be used
    ///     directly from server-side code that renders the grid to an HTML string (formerly RenderControl).
    /// </summary>
    [CLSCompliant(false)]
    public sealed class MixERPGrid
    {
        private readonly List<MixERPGridRow> rows = new List<MixERPGridRow>();

        public MixERPGrid() : this(true)
        {
        }

        public MixERPGrid(bool htmlEncode)
        {
            this.HtmlEncode = htmlEncode;
            this.Initialize();
        }

        public string ID { get; set; }

        public string CssClass { get; set; }

        public MixERPGridLines GridLines { get; set; }

        public string BorderStyle { get; set; }

        public string EmptyDataText { get; set; }

        /// <summary>HTML-encodes the values of auto-generated string columns (the constructor argument of the original).</summary>
        public bool HtmlEncode { get; set; }

        public bool AutoGenerateColumns { get; set; }

        public bool ShowHeader { get; set; }

        public string RowCssClass { get; set; }

        public string AlternatingRowCssClass { get; set; }

        public IList<MixERPGridColumn> Columns { get; set; }

        public object DataSource { get; set; }

        public Action<MixERPGridRowEventArgs> RowCreated { get; set; }

        public Action<MixERPGridRowEventArgs> RowDataBound { get; set; }

        public Action DataBound { get; set; }

        public MixERPGridRow HeaderRow { get; private set; }

        public IReadOnlyList<MixERPGridRow> Rows
        {
            get { return this.rows; }
        }

        /// <summary>The empty data row, set when the data source has no rows.</summary>
        public MixERPGridRow EmptyDataRow { get; private set; }

        /// <summary>True when the header row renders inside &lt;thead&gt; (TableSection = TableHeader).</summary>
        public bool HeaderInTableHead { get; private set; }

        public int FieldCount { get; private set; }

        private void Initialize()
        {
            this.CssClass += "ui striped table ";
            this.GridLines = MixERPGridLines.None;
            this.EmptyDataText = CommonResource.NoRecordFound;
            this.AutoGenerateColumns = true;
            this.ShowHeader = true;
            this.Columns = new List<MixERPGridColumn>();
        }

        /// <summary>Binds <see cref="DataSource" />: builds the header, data and empty rows and raises the callbacks.</summary>
        public void DataBind()
        {
            this.rows.Clear();
            this.HeaderRow = null;
            this.EmptyDataRow = null;
            this.HeaderInTableHead = false;

            IEnumerable data = ResolveData(this.DataSource);
            List<object> items = data == null ? new List<object>() : data.Cast<object>().ToList();
            List<GridField> fields = this.CreateFields(data, items);
            this.FieldCount = fields.Count;

            if (items.Count > 0 && this.ShowHeader)
            {
                MixERPGridRow header = new MixERPGridRow(MixERPGridRowType.Header, -1, null);

                foreach (GridField field in fields)
                {
                    header.Cells.Add(field.CreateCell());
                }

                this.OnRowCreated(header);

                foreach (GridField field in fields)
                {
                    field.InitializeHeaderCell(header.Cells[fields.IndexOf(field)]);
                }

                this.OnRowDataBound(header);
                this.HeaderRow = header;
            }

            for (int index = 0; index < items.Count; index++)
            {
                object item = items[index];
                MixERPGridRow row = new MixERPGridRow(MixERPGridRowType.DataRow, index, item);
                row.CssClass = index % 2 == 1 && !string.IsNullOrWhiteSpace(this.AlternatingRowCssClass) ? this.AlternatingRowCssClass : this.RowCssClass;

                foreach (GridField field in fields)
                {
                    row.Cells.Add(field.CreateCell());
                }

                this.OnRowCreated(row);

                for (int i = 0; i < fields.Count; i++)
                {
                    fields[i].InitializeDataCell(row.Cells[i], item, this.HtmlEncode);
                }

                this.OnRowDataBound(row);
                this.rows.Add(row);
            }

            if (items.Count == 0)
            {
                MixERPGridRow empty = new MixERPGridRow(MixERPGridRowType.EmptyDataRow, -1, null);
                empty.Cells.Add(new MixERPGridCell
                {
                    Text = this.EmptyDataText,
                    ColumnSpan = fields.Count
                });

                this.OnRowCreated(empty);
                this.OnRowDataBound(empty);
                this.EmptyDataRow = empty;
            }

            this.OnDataBound();
        }

        private void OnDataBound()
        {
            if (this.rows.Count.Equals(0))
            {
                return;
            }

            if (this.HeaderRow == null)
            {
                return;
            }

            this.HeaderInTableHead = true;

            if (this.DataBound != null)
            {
                this.DataBound();
            }
        }

        private void OnRowCreated(MixERPGridRow row)
        {
            if (this.RowCreated != null)
            {
                this.RowCreated(new MixERPGridRowEventArgs(row));
            }
        }

        private void OnRowDataBound(MixERPGridRow row)
        {
            foreach (MixERPGridCell cell in row.Cells)
            {
                if (!cell.IsAutoGenerated)
                {
                    continue;
                }

                if (row.RowType == MixERPGridRowType.Header)
                {
                    cell.CssClass = "text left";
                }

                switch (cell.DataType)
                {
                    case "System.Decimal":
                    case "System.Double":
                    case "System.Single":
                        cell.CssClass = "text right";

                        if (row.RowType == MixERPGridRowType.DataRow)
                        {
                            decimal value = Conversion.TryCastDecimal(cell.Text);

                            if (!value.Equals(0))
                            {
                                cell.Text = value.ToString("N", CultureInfo.CurrentCulture);
                            }
                        }
                        break;
                    case "System.DateTime":
                        if (row.RowType == MixERPGridRowType.DataRow)
                        {
                            DateTime date = Conversion.TryCastDate(cell.Text);

                            if (date.Date == date)
                            {
                                cell.Text = Conversion.TryCastDate(cell.Text).ToString("D", CultureInfo.CurrentCulture);
                            }
                            else
                            {
                                cell.Text = Conversion.TryCastDate(cell.Text).ToString("F", CultureInfo.CurrentCulture);
                            }
                        }

                        break;
                }
            }

            if (this.RowDataBound != null)
            {
                this.RowDataBound(new MixERPGridRowEventArgs(row));
            }
        }

        /// <summary>The class attribute of the table.</summary>
        public string GetTableCssClass()
        {
            return this.CssClass;
        }

        /// <summary>The rules attribute of the table (GridView GridLines rendering).</summary>
        public string GetRules()
        {
            switch (this.GridLines)
            {
                case MixERPGridLines.Horizontal:
                    return "rows";
                case MixERPGridLines.Vertical:
                    return "cols";
                case MixERPGridLines.Both:
                    return "all";
                default:
                    return null;
            }
        }

        /// <summary>The border attribute of the table (GridView GridLines rendering).</summary>
        public string GetBorder()
        {
            return this.GridLines == MixERPGridLines.None ? null : "1";
        }

        /// <summary>The style attribute of the table.</summary>
        public string GetTableStyle()
        {
            string style = string.Empty;

            if (!string.IsNullOrWhiteSpace(this.BorderStyle))
            {
                style += "border-style:" + this.BorderStyle + ";";
            }

            return style + "border-collapse:collapse;";
        }

        /// <summary>Renders the bound grid to HTML. Cell templates are not rendered (their Text is used).</summary>
        public string RenderHtml()
        {
            StringBuilder html = new StringBuilder();
            html.Append("<table cellspacing=\"0\"");
            AppendAttribute(html, "rules", this.GetRules());
            AppendAttribute(html, "border", this.GetBorder());
            AppendAttribute(html, "id", this.ID);
            AppendAttribute(html, "class", this.GetTableCssClass());
            AppendAttribute(html, "style", this.GetTableStyle());
            html.Append('>');

            if (this.HeaderRow != null && this.HeaderInTableHead)
            {
                html.Append("<thead>");
                AppendRow(html, this.HeaderRow, "th");
                html.Append("</thead>");
            }

            html.Append("<tbody>");

            if (this.HeaderRow != null && !this.HeaderInTableHead)
            {
                AppendRow(html, this.HeaderRow, "th");
            }

            foreach (MixERPGridRow row in this.rows)
            {
                AppendRow(html, row, "td");
            }

            if (this.EmptyDataRow != null)
            {
                AppendRow(html, this.EmptyDataRow, "td");
            }

            html.Append("</tbody></table>");
            return html.ToString();
        }

        /// <summary>The HTML of a cell, rendering a non-breaking space for empty text like TableCell.</summary>
        public static string GetCellHtml(MixERPGridCell cell)
        {
            if (cell == null || string.IsNullOrEmpty(cell.Text))
            {
                return "&nbsp;";
            }

            return cell.Text;
        }

        private static void AppendRow(StringBuilder html, MixERPGridRow row, string cellTag)
        {
            if (!row.Visible)
            {
                return;
            }

            html.Append("<tr");
            AppendAttribute(html, "class", row.CssClass);
            html.Append('>');

            foreach (MixERPGridCell cell in row.Cells)
            {
                html.Append('<').Append(cellTag);

                if (cellTag == "th")
                {
                    html.Append(" scope=\"col\"");
                }

                AppendAttribute(html, "class", cell.CssClass);
                AppendAttribute(html, "colspan", cell.ColumnSpan > 0 ? cell.ColumnSpan.ToString(CultureInfo.InvariantCulture) : null);
                html.Append('>').Append(GetCellHtml(cell)).Append("</").Append(cellTag).Append('>');
            }

            html.Append("</tr>");
        }

        private static void AppendAttribute(StringBuilder html, string name, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            html.Append(' ').Append(name).Append("=\"").Append(WebUtility.HtmlEncode(value)).Append('"');
        }

        private static IEnumerable ResolveData(object dataSource)
        {
            if (dataSource == null)
            {
                return null;
            }

            DataSet set = dataSource as DataSet;
            if (set != null)
            {
                return set.Tables.Count > 0 ? set.Tables[0].DefaultView : null;
            }

            DataTable table = dataSource as DataTable;
            if (table != null)
            {
                return table.DefaultView;
            }

            IListSource listSource = dataSource as IListSource;
            if (listSource != null)
            {
                return listSource.GetList();
            }

            if (dataSource is string)
            {
                return new[] { dataSource };
            }

            return dataSource as IEnumerable;
        }

        private List<GridField> CreateFields(IEnumerable data, List<object> items)
        {
            List<GridField> fields = new List<GridField>();

            if (this.Columns != null)
            {
                fields.AddRange(this.Columns.Where(c => c != null && c.Visible).Select(c => new GridField(c)));
            }

            if (!this.AutoGenerateColumns || data == null)
            {
                return fields;
            }

            PropertyDescriptorCollection properties = null;

            ITypedList typedList = data as ITypedList;
            if (typedList != null)
            {
                properties = typedList.GetItemProperties(null);
            }
            else if (items.Count > 0)
            {
                object first = items[0];

                DataRow dataRow = first as DataRow;
                if (dataRow != null)
                {
                    properties = ((ITypedList)dataRow.Table.DefaultView).GetItemProperties(null);
                }
                else if (IsBindableType(first.GetType()))
                {
                    fields.Add(GridField.ForItem(first.GetType()));
                    return fields;
                }
                else
                {
                    properties = TypeDescriptor.GetProperties(first);
                }
            }
            else
            {
                Type elementType = GetElementType(data.GetType());

                if (elementType != null)
                {
                    if (IsBindableType(elementType))
                    {
                        fields.Add(GridField.ForItem(elementType));
                        return fields;
                    }

                    properties = TypeDescriptor.GetProperties(elementType);
                }
            }

            if (properties == null)
            {
                return fields;
            }

            foreach (PropertyDescriptor property in properties)
            {
                if (IsBindableType(property.PropertyType))
                {
                    fields.Add(GridField.ForProperty(property));
                }
            }

            return fields;
        }

        private static Type GetElementType(Type sequenceType)
        {
            if (sequenceType.IsArray)
            {
                return sequenceType.GetElementType();
            }

            Type enumerable = sequenceType.GetInterfaces()
                .Concat(new[] { sequenceType })
                .FirstOrDefault(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IEnumerable<>));

            return enumerable == null ? null : enumerable.GetGenericArguments()[0];
        }

        internal static bool IsBindableType(Type type)
        {
            if (type == null)
            {
                return false;
            }

            Type underlying = Nullable.GetUnderlyingType(type);
            if (underlying != null)
            {
                type = underlying;
            }

            return type.IsPrimitive || type.IsEnum ||
                   type == typeof(string) || type == typeof(DateTime) || type == typeof(decimal) ||
                   type == typeof(Guid) || type == typeof(DateTimeOffset) || type == typeof(TimeSpan);
        }

        private sealed class GridField
        {
            private readonly MixERPGridColumn column;
            private readonly PropertyDescriptor property;
            private readonly Type itemType;
            private readonly string name;

            public GridField(MixERPGridColumn column)
            {
                this.column = column;
            }

            private GridField(PropertyDescriptor property)
            {
                this.property = property;
                this.name = property.Name;
            }

            private GridField(Type itemType)
            {
                this.itemType = itemType;
                this.name = "Item";
            }

            public static GridField ForProperty(PropertyDescriptor property)
            {
                return new GridField(property);
            }

            public static GridField ForItem(Type itemType)
            {
                return new GridField(itemType);
            }

            private bool IsAutoGenerated
            {
                get { return this.column == null; }
            }

            private bool IsBooleanColumn
            {
                get
                {
                    Type type = this.property != null ? this.property.PropertyType : this.itemType;

                    if (type == null)
                    {
                        return false;
                    }

                    return (Nullable.GetUnderlyingType(type) ?? type) == typeof(bool);
                }
            }

            private string DataTypeName
            {
                get
                {
                    if (this.property != null)
                    {
                        return this.property.PropertyType.FullName;
                    }

                    return this.itemType == null ? null : this.itemType.FullName;
                }
            }

            public MixERPGridCell CreateCell()
            {
                return new MixERPGridCell
                {
                    IsAutoGenerated = this.IsAutoGenerated,
                    DataType = this.IsAutoGenerated ? this.DataTypeName : null,
                    Column = this.column
                };
            }

            public void InitializeHeaderCell(MixERPGridCell cell)
            {
                if (this.IsAutoGenerated)
                {
                    // AutoGeneratedField header text is the column name, rendered as-is (not encoded) like GridView.
                    cell.Text = this.name;
                    return;
                }

                cell.CssClass = this.column.HeaderCssClass;

                if (this.column.HeaderTemplate != null)
                {
                    cell.Template = this.column.HeaderTemplate;
                }

                cell.Text = WebUtility.HtmlEncode(this.column.HeaderText ?? string.Empty);
            }

            public void InitializeDataCell(MixERPGridCell cell, object item, bool htmlEncodeStrings)
            {
                if (this.IsAutoGenerated)
                {
                    object value = this.property != null ? GetValue(item, this.property) : item;

                    if (this.IsBooleanColumn)
                    {
                        // GridView renders auto-generated Boolean columns as a disabled check box.
                        bool isChecked = value is bool && (bool)value;
                        cell.Text = isChecked
                            ? "<span class=\"aspNetDisabled\"><input type=\"checkbox\" checked=\"checked\" disabled=\"disabled\" /></span>"
                            : "<span class=\"aspNetDisabled\"><input type=\"checkbox\" disabled=\"disabled\" /></span>";
                        return;
                    }

                    // AutoGeneratedField: string columns use the grid's htmlEncode setting, all others encode.
                    bool encode = this.DataTypeName != "System.String" || htmlEncodeStrings;
                    cell.Text = FormatValue(value, null, encode);
                    return;
                }

                cell.CssClass = this.column.ItemCssClass;

                if (this.column.CellTemplate != null)
                {
                    cell.Template = this.column.CellTemplate(item);
                }

                if (!string.IsNullOrWhiteSpace(this.column.DataField))
                {
                    cell.Text = FormatValue(GetValue(item, this.column.DataField), this.column.DataFormatString, this.column.HtmlEncode);
                }
            }

            private static string FormatValue(object value, string format, bool encode)
            {
                if (value == null || value == DBNull.Value)
                {
                    return string.Empty;
                }

                string text = string.IsNullOrEmpty(format)
                    ? Convert.ToString(value, CultureInfo.CurrentCulture)
                    : string.Format(CultureInfo.CurrentCulture, format, value);

                return encode ? WebUtility.HtmlEncode(text) : text;
            }

            private static object GetValue(object item, PropertyDescriptor property)
            {
                DataRow dataRow = item as DataRow;
                if (dataRow != null)
                {
                    return dataRow[property.Name];
                }

                return property.GetValue(item);
            }

            private static object GetValue(object item, string field)
            {
                if (item == null)
                {
                    return null;
                }

                DataRow dataRow = item as DataRow;
                if (dataRow != null)
                {
                    return dataRow.Table.Columns.Contains(field) ? dataRow[field] : null;
                }

                PropertyDescriptor descriptor = TypeDescriptor.GetProperties(item).Find(field, true);
                return descriptor == null ? null : descriptor.GetValue(item);
            }
        }
    }
}
