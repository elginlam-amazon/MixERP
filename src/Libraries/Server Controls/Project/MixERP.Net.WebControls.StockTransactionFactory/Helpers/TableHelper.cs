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

using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.StockTransactionFactory.Helpers
{
    /// <summary>
    ///     Table cell builders. The former HtmlTableCell/TableHeaderCell/TableRow controls are now
    ///     <see cref="TagBuilder" />s rendered into the component markup.
    /// </summary>
    internal static class TableHelper
    {
        internal static TagBuilder GetFieldCell()
        {
            TagBuilder cell = new TagBuilder("td");
            cell.Attributes["class"] = "ui field";
            return cell;
        }

        /// <summary>
        ///     Adds a cell whose content is raw HTML (the former HtmlTableCell.InnerHtml).
        /// </summary>
        internal static void AddCell(TagBuilder row, string text)
        {
            TagBuilder cell = new TagBuilder("td");
            cell.InnerHtml.AppendHtml(text ?? string.Empty);
            row.InnerHtml.AppendHtml(cell);
        }

        internal static void CreateHeaderCell(TagBuilder row, string text, string targetControlId)
        {
            TagBuilder cell = new TagBuilder("th");

            if (targetControlId != null)
            {
                TagBuilder label = HtmlControlHelper.GetLabel(text, targetControlId);
                cell.InnerHtml.AppendHtml(label);
            }
            else
            {
                // TableCell.Text was written without encoding.
                cell.InnerHtml.AppendHtml(text ?? string.Empty);
            }

            row.InnerHtml.AppendHtml(cell);
        }
    }
}
