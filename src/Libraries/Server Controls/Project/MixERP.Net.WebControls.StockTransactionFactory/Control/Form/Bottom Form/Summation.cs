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
        private static void AddGrandTotalField(TagBuilder container)
        {
            TagBuilder field = HtmlControlHelper.GetField();

            // The label target id "GrandTotalInputTextInputText" is the original (mismatched) value; kept as is.
            TagBuilder label = HtmlControlHelper.GetLabel(Titles.GrandTotal, "GrandTotalInputTextInputText");
            field.InnerHtml.AppendHtml(label);

            TagBuilder grandTotalInputTextInputText = CreateInput("GrandTotalInputText", "text");
            grandTotalInputTextInputText.Attributes["class"] = "currency";
            grandTotalInputTextInputText.Attributes["readonly"] = "readonly";
            field.InnerHtml.AppendHtml(grandTotalInputTextInputText);

            container.InnerHtml.AppendHtml(field);
        }

        private static void AddRunningTotalField(TagBuilder container)
        {
            TagBuilder field = HtmlControlHelper.GetField();

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.RunningTotal, "RunningTotalInputText");
            field.InnerHtml.AppendHtml(label);

            TagBuilder runningTotalInputText = CreateInput("RunningTotalInputText", "text");
            runningTotalInputText.Attributes["class"] = "currency";
            runningTotalInputText.Attributes["readonly"] = "readonly";
            field.InnerHtml.AppendHtml(runningTotalInputText);

            container.InnerHtml.AppendHtml(field);
        }

        private static void AddTaxTotalField(TagBuilder container)
        {
            TagBuilder field = HtmlControlHelper.GetField();

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.TaxTotal, "TaxTotalInputText");
            field.InnerHtml.AppendHtml(label);

            TagBuilder taxTotalInputText = CreateInput("TaxTotalInputText", "text");
            taxTotalInputText.Attributes["class"] = "currency";
            taxTotalInputText.Attributes["readonly"] = "readonly";
            field.InnerHtml.AppendHtml(taxTotalInputText);

            container.InnerHtml.AppendHtml(field);
        }

        private static void AddTotalFields(TagBuilder container)
        {
            TagBuilder fields = HtmlControlHelper.GetFields("three fields");

            AddRunningTotalField(fields);
            AddTaxTotalField(fields);
            AddGrandTotalField(fields);

            container.InnerHtml.AppendHtml(fields);
        }
    }
}
