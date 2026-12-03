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
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.PartyControl
{
    public partial class PartyControl
    {
        private static TagBuilder GetHeader()
        {
            TagBuilder form = ControlHelper.GetGenericControl(@"div", @"ui form");
            TagBuilder fields = ControlHelper.GetGenericControl("div", "inline fields");

            TagBuilder partyCodeField = ControlHelper.GetGenericControl(@"div", @"small field");

            // The legacy Literal rendered its text without encoding.
            partyCodeField.InnerHtml.AppendHtml(ControlHelper.GetLabelText(@"PartyCodeTextBox", Titles.SelectCustomer));

            TagBuilder partyCodeTextBox = ControlHelper.GetInputText(@"PartyCodeTextBox", string.Empty);
            partyCodeField.InnerHtml.AppendHtml(partyCodeTextBox);

            fields.InnerHtml.AppendHtml(partyCodeField);

            TagBuilder partyDropDownListField = ControlHelper.GetGenericControl("div", "medium field");
            TagBuilder partyDropDownList = ControlHelper.GetSelect(@"PartyDropDownList", string.Empty);
            partyDropDownListField.InnerHtml.AppendHtml(partyDropDownList);

            fields.InnerHtml.AppendHtml(partyDropDownListField);

            TagBuilder goButton = ControlHelper.GetButton(@"GoButton", @"ui small teal button", Titles.Go);
            fields.InnerHtml.AppendHtml(goButton);

            form.InnerHtml.AppendHtml(fields);
            return form;
        }
    }
}
