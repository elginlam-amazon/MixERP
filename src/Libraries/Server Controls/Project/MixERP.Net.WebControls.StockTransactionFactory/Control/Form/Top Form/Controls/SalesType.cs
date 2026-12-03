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
using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void AddSalesTypeField(TagBuilder container)
        {
            TagBuilder salesTypeDiv = HtmlControlHelper.GetField();
            salesTypeDiv.Attributes["id"] = "SalesTypeDiv";
            salesTypeDiv.Attributes["style"] = "width:200px";

            TagBuilder field = HtmlControlHelper.GetField();

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.SalesType, "SalesTypeSelect");
            field.InnerHtml.AppendHtml(label);

            TagBuilder salesTypeSelect = CreateSelect("SalesTypeSelect");

            // The former DataSource/DataTextField="Text"/DataValueField="Value"/DataBind().
            foreach (SelectListItem item in this.GetSalesTypes())
            {
                TagBuilder option = new TagBuilder("option");

                if (item.Selected)
                {
                    option.Attributes["selected"] = "selected";
                }

                option.Attributes["value"] = item.Value;
                option.InnerHtml.SetContent(item.Text);
                salesTypeSelect.InnerHtml.AppendHtml(option);
            }

            field.InnerHtml.AppendHtml(salesTypeSelect);
            salesTypeDiv.InnerHtml.AppendHtml(field);

            container.InnerHtml.AppendHtml(salesTypeDiv);
        }

        private IEnumerable<SelectListItem> GetSalesTypes()
        {
            Collection<SelectListItem> items = new Collection<SelectListItem>();
            items.Add(new SelectListItem(Titles.TaxableSales, "1"));
            items.Add(new SelectListItem(Titles.NonTaxableSales, "0"));

            if (this.model.NonTaxableSales)
            {
                items[1].Selected = true;
            }

            return items;
        }
    }
}
