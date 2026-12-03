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
using MixERP.Net.Common.Helpers;
using MixERP.Net.Entities;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void CreateTopFormPanel(ICollection<RenderFragment> container)
        {
            TagBuilder segment = HtmlControlHelper.GetSegment();

            // The table hosts the DateTextBox component, so it is composed as a render fragment:
            // the label row and the cells are TagBuilders, the date cell is the component.
            TagBuilder labels = this.AddTopFormLabels();
            List<RenderFragment> controls = new List<RenderFragment>();
            this.AddTopFormControls(controls);

            container.Add(builder =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "class", segment.Attributes["class"]);

                builder.OpenElement(2, "table");
                builder.AddAttribute(3, "class", "ui form");

                builder.AddMarkupContent(4, ToHtml(labels));

                builder.OpenElement(5, "tr");

                foreach (RenderFragment cell in controls)
                {
                    builder.AddContent(6, cell);
                }

                builder.CloseElement();
                builder.CloseElement();
                builder.CloseElement();
            });

            TagBuilder form = HtmlControlHelper.GetForm();
            TagBuilder fields = HtmlControlHelper.GetFields("two fields");

            if (this.ShowShippingInformation)
            {
                AddShippingAddressCompositeField(fields);
            }

            if (this.Book == TranBook.Sales && this.ShowSalesType)
            {
                this.AddSalesTypeField(fields);
            }

            form.InnerHtml.AppendHtml(fields);
            AddContent(container, form);
        }
    }
}
