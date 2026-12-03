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

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.ScrudFactory.Helpers;
using System;
using System.Globalization;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private void FormGridView_RowDataBound(MixERPGridRowEventArgs e)
        {
            if (e == null)
            {
                return;
            }

            switch (e.Row.RowType)
            {
                case MixERPGridRowType.DataRow:
                    if (e.Row.Cells.Count > 1)
                    {
                        //Formerly an HtmlInputRadioButton (Name/ID "SelectRadio", ClientIDMode.Predictable) added to the
                        //first cell. The id starts with "SelectRadio" and is unique per row; the value is the key column.
                        string radioId = "SelectRadio_" + e.Row.RowIndex.ToString(CultureInfo.InvariantCulture);
                        string radioValue = e.Row.Cells[1].Text;

                        //radio.Attributes.Add("onclick", "scrudSelectRadioById(this.id);");
                        e.Row.Cells[0].Template = this.GetSelectRadio(radioId, radioValue);
                    }

                    break;
                case MixERPGridRowType.Header:
                    for (var i = 1; i < e.Row.Cells.Count; i++)
                    {
                        var cellText = e.Row.Cells[i].Text;
                        cellText = ScrudLocalizationHelper.GetResourceString(this.GetResourceClassName(), cellText);
                        e.Row.Cells[i].Text = cellText;
                    }

                    break;
            }
        }

        private RenderFragment GetSelectRadio(string radioId, string radioValue)
        {
            return (RenderTreeBuilder builder) =>
            {
                builder.OpenElement(0, "input");
                builder.AddAttribute(1, "type", "radio");
                builder.AddAttribute(2, "name", radioId);
                builder.AddAttribute(3, "id", radioId);
                builder.AddAttribute(4, "value", radioValue);
                builder.AddAttribute(5, "checked", this.selectedRadioValue != null && string.Equals(this.selectedRadioValue, radioValue, StringComparison.Ordinal));
                builder.CloseElement();
            };
        }
    }
}
