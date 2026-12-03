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
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void AddPartyCodeInputTextCell(ICollection<RenderFragment> row)
        {
            TagBuilder cell = Helpers.TableHelper.GetFieldCell();

            this.partyCodeInputText = CreateInput("PartyCodeInputText", "text");
            this.partyCodeInputText.Attributes["title"] = "F2";
            cell.InnerHtml.AppendHtml(this.partyCodeInputText);

            AddContent(row, cell);
        }

        private static void AddPartySelectCell(ICollection<RenderFragment> row)
        {
            TagBuilder cell = Helpers.TableHelper.GetFieldCell();

            TagBuilder partySelect = CreateSelect("PartySelect");
            partySelect.Attributes["title"] = "F2";
            cell.InnerHtml.AppendHtml(partySelect);

            AddContent(row, cell);
        }
    }
}
