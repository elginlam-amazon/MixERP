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
using System.Globalization;
using Microsoft.AspNetCore.Components;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.StockAdjustmentFactory
{
    public partial class FormView
    {
        /// <summary>
        ///     Builds one header cell of the grid. With no associated control the text is written raw
        ///     (as TableHeaderCell.Text was); otherwise it is an HTML-encoded &lt;label for="..."&gt;.
        /// </summary>
        private static RenderFragment GetHeaderCell(string innerText, string AssociatedControlId, bool alignRight, int width)
        {
            return builder =>
            {
                builder.OpenElement(0, "th");

                if (alignRight)
                {
                    builder.AddAttribute(1, "class", "text-right");
                }

                if (width > 0)
                {
                    builder.AddAttribute(2, "style", "width:" + width.ToString(CultureInfo.InvariantCulture) + "px;");
                }

                if (string.IsNullOrWhiteSpace(AssociatedControlId))
                {
                    builder.AddMarkupContent(3, innerText);
                }
                else
                {
                    builder.OpenElement(4, "label");
                    builder.AddAttribute(5, "for", AssociatedControlId);
                    builder.AddContent(6, innerText);
                    builder.CloseElement();
                }

                builder.CloseElement();
            };
        }

        /// <summary>
        ///     The header cells of the grid (rendered in the table's &lt;thead&gt; by FormView.razor).
        /// </summary>
        private IEnumerable<RenderFragment> GetHeaderRow()
        {
            List<RenderFragment> cells = new List<RenderFragment>();

            if (!this.HideSides)
            {
                cells.Add(GetHeaderCell(Titles.Type, "TransactionTypeSelect", false, 80));
            }

            cells.Add(GetHeaderCell(Titles.Store, "StoreSelect", false, 140));
            cells.Add(GetHeaderCell(Titles.ItemCode, "ItemCodeInputText", false, 90));
            cells.Add(GetHeaderCell(Titles.ItemName, "ItemSelect", false, 0));
            cells.Add(GetHeaderCell(Titles.Unit, "UnitSelect", false, 120));
            cells.Add(GetHeaderCell(Titles.Quantity, "QuantityInputText", true, 120));
            cells.Add(GetHeaderCell(Titles.Action, null, false, 120));

            return cells;
        }
    }
}
