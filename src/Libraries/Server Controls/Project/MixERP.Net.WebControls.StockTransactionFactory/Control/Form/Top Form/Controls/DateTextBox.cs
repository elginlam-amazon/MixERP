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
using MixERP.Net.Entities;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void AddDateTextBoxCell(ICollection<RenderFragment> row)
        {
            row.Add(builder =>
            {
                builder.OpenElement(0, "td");
                builder.AddAttribute(1, "class", "ui field");

                builder.OpenComponent<DateTextBox>(2);
                builder.AddComponentParameter(3, nameof(DateTextBox.ID), "DateTextBox");
                builder.AddComponentParameter(4, nameof(DateTextBox.OfficeId), this.OfficeId);
                builder.AddComponentParameter(5, nameof(DateTextBox.Mode), FrequencyType.Today);
                builder.AddComponentParameter(6, nameof(DateTextBox.CssClass), "date");
                builder.AddComponentParameter(7, nameof(DateTextBox.Catalog), this.Catalog);
                builder.AddComponentReferenceCapture(8, component => this.dateTextBox = component as DateTextBox);
                builder.CloseComponent();

                builder.CloseElement();
            });
        }
    }
}
