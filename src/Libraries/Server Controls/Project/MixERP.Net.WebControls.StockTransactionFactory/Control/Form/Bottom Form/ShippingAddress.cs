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
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private static void AddShippingAddressTextAreaField(TagBuilder container)
        {
            TagBuilder shippingAddressDiv = HtmlControlHelper.GetField();
            shippingAddressDiv.Attributes["id"] = "ShippingAddressDiv";

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.ShippingAddress, "ShippingAddressTextArea");
            shippingAddressDiv.InnerHtml.AppendHtml(label);

            TagBuilder shippingAddressTextArea = CreateTextArea("ShippingAddressTextArea");
            shippingAddressTextArea.Attributes["readonly"] = "readonly";
            shippingAddressDiv.InnerHtml.AppendHtml(shippingAddressTextArea);

            container.InnerHtml.AppendHtml(shippingAddressDiv);
        }
    }
}
