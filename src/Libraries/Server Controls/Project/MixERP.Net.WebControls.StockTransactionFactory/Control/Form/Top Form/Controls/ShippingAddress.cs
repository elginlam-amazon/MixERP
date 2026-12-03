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
        private static void AddShippingAddressCompositeField(TagBuilder container)
        {
            TagBuilder shippingAddressInfoDiv = HtmlControlHelper.GetField();
            shippingAddressInfoDiv.Attributes["id"] = "ShippingAddressInfoDiv";
            shippingAddressInfoDiv.Attributes["style"] = "width:500px;";

            TagBuilder fields = HtmlControlHelper.GetFields("two fields");
            AddShippingCompanyField(fields);
            AddShippingAddressField(fields);
            shippingAddressInfoDiv.InnerHtml.AppendHtml(fields);

            container.InnerHtml.AppendHtml(shippingAddressInfoDiv);
        }

        private static void AddShippingAddressField(TagBuilder container)
        {
            TagBuilder field = HtmlControlHelper.GetField();

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.ShippingAddress, "ShippingAddressSelect");
            field.InnerHtml.AppendHtml(label);

            TagBuilder shippingAddressSelect = CreateSelect("ShippingAddressSelect");
            field.InnerHtml.AppendHtml(shippingAddressSelect);

            container.InnerHtml.AppendHtml(field);
        }

        private static void AddShippingCompanyField(TagBuilder container)
        {
            TagBuilder field = HtmlControlHelper.GetField();

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.ShippingCompany, "ShippingCompanySelect");
            field.InnerHtml.AppendHtml(label);

            TagBuilder shippingCompanySelect = CreateSelect("ShippingCompanySelect");
            field.InnerHtml.AppendHtml(shippingCompanySelect);

            container.InnerHtml.AppendHtml(field);
        }
    }
}
