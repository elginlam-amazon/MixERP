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
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Entities.Models.Transactions;
using Newtonsoft.Json;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void CreateGrid(ICollection<RenderFragment> container)
        {
            TagBuilder div = new TagBuilder("div");
            div.Attributes["style"] = "width:100%;overflow:auto;";
            div.Attributes["class"] = "ui form vpad16";

            TagBuilder productGridView = new TagBuilder("table");
            productGridView.Attributes["id"] = "ProductGridView";
            productGridView.Attributes["class"] = "ui table";

            string style = ConfigurationHelper.GetStockTransactionFactoryParameter("GridStyle");

            if (!string.IsNullOrEmpty(style))
            {
                productGridView.Attributes["style"] = style;
            }

            CreateHeaderRow(productGridView);
            this.CreateFooterRow(productGridView);

            div.InnerHtml.AppendHtml(productGridView);
            AddContent(container, div);
        }

        private void BindGridView()
        {
            Collection<ProductDetail> table = this.GetTable();

            if (table.Count > 0)
            {
                List<string[]> rowData = new List<string[]>();

                foreach (ProductDetail row in table)
                {
                    string[] colData = new string[12];

                    colData[0] = row.ItemCode;
                    colData[1] = row.ItemName;
                    colData[2] = row.Quantity.ToString(CultureInfo.CurrentCulture);
                    colData[3] = row.Unit;
                    colData[4] = row.Price.ToString(CultureInfo.CurrentCulture);
                    colData[5] = row.Amount.ToString(CultureInfo.CurrentCulture);
                    colData[6] = row.Discount.ToString(CultureInfo.CurrentCulture);
                    colData[7] = row.ShippingCharge.ToString(CultureInfo.CurrentCulture);
                    colData[8] = row.Subtotal.ToString(CultureInfo.CurrentCulture);
                    colData[9] = row.TaxCode == null ? null : row.TaxCode.ToString(CultureInfo.CurrentCulture);
                    colData[10] = row.Tax.ToString(CultureInfo.CurrentCulture);
                    colData[11] = row.Total.ToString(CultureInfo.CurrentCulture);

                    rowData.Add(colData);
                }

                // JavaScriptSerializer escaped <, >, & and ' as \uXXXX; EscapeHtml keeps that output.
                JsonSerializerSettings settings = new JsonSerializerSettings
                {
                    StringEscapeHandling = StringEscapeHandling.EscapeHtml
                };

                string data = JsonConvert.SerializeObject(rowData, settings);
                SetValue(this.productGridViewDataHidden, data);
            }
        }
    }
}
