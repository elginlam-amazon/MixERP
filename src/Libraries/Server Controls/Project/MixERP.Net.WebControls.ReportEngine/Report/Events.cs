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

using System.Threading;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.ReportEngine
{
    public partial class Report
    {
        /// <summary>
        ///     Ports GridView_DataBound: shows the footer row with the running total text and the running totals.
        ///     Raised by <see cref="MixERPGrid" /> after binding, only when the grid has rows.
        /// </summary>
        private void GridView_DataBound(ReportGrid model)
        {
            MixERPGrid grid = model.Grid;
            int arg = Conversion.TryCastInteger(grid.ID.Replace("GridView", ""));

            if (string.IsNullOrWhiteSpace(this.runningTotalFieldIndicesCollection[arg]))
            {
                return;
            }

            if (model.FooterRow == null)
            {
                return;
            }

            model.FooterRow.Visible = true;

            for (int i = 0; i < this.runningTotalTextColumnIndexCollection[arg]; i++)
            {
                model.FooterRow.Cells[i].Visible = false;
            }

            model.FooterRow.Cells[this.runningTotalTextColumnIndexCollection[arg]].ColumnSpan = this.runningTotalTextColumnIndexCollection[arg] + 1;
            model.FooterRow.Cells[this.runningTotalTextColumnIndexCollection[arg]].Text = this.RunningTotalText;
            model.FooterRow.Cells[this.runningTotalTextColumnIndexCollection[arg]].Style = "text-align:right;";
            model.FooterRow.Cells[this.runningTotalTextColumnIndexCollection[arg]].Bold = true;

            foreach (string field in this.runningTotalFieldIndicesCollection[arg].Split(','))
            {
                int index = Conversion.TryCastInteger(field.Trim());
                decimal total = 0;

                if (index > 0)
                {
                    foreach (MixERPGridRow row in grid.Rows)
                    {
                        if (row.RowType == MixERPGridRowType.DataRow)
                        {
                            total += Conversion.TryCastDecimal(row.Cells[index].Text);
                        }
                    }

                    model.FooterRow.Cells[index].Text = string.Format(Thread.CurrentThread.CurrentCulture, "{0:N}", total);
                    model.FooterRow.Cells[index].CssClass = "text right";
                    model.FooterRow.Cells[index].Bold = true;
                }
            }
        }

        private void GridView_RowDataBound(MixERPGrid grid, MixERPGridRowEventArgs e)
        {
            if (e.Row.RowType == MixERPGridRowType.Header)
            {
                for (int i = 0; i < e.Row.Cells.Count; i++)
                {
                    string cellText = e.Row.Cells[i].Text;
                    string className = ConfigurationHelper.GetReportParameter("ResourceClassName");

                    string localized = ResourceManager.GetString(className, cellText);

                    cellText = localized;
                    e.Row.Cells[i].Text = cellText;
                }
            }

            if (e.Row.RowType == MixERPGridRowType.DataRow)
            {
                int arg = Conversion.TryCastInteger(grid.ID.Replace("GridView", ""));

                //Apply formatting on decimal fields
                if (string.IsNullOrWhiteSpace(this.decimalFieldIndicesCollection[arg]))
                {
                    return;
                }

                string decimalFields = this.decimalFieldIndicesCollection[arg];
                foreach (string fieldIndex in decimalFields.Split(','))
                {
                    int index = Conversion.TryCastInteger(fieldIndex);
                    decimal value = Conversion.TryCastDecimal(e.Row.Cells[index].Text);
                    e.Row.Cells[index].Text = string.Format(Thread.CurrentThread.CurrentCulture, "{0:N}", value);
                    e.Row.Cells[index].CssClass = "text right";
                }
            }
        }
    }
}
