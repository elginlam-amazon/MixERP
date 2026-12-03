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

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.PartyControl
{
    public partial class PartyControl
    {
        private void AddHiddenField(IHtmlContentBuilder p, string id)
        {
            // Replaces the WebForms HiddenField: <input type="hidden" name="{id}" id="{id}" />.
            TagBuilder hidden = new TagBuilder("input");
            hidden.TagRenderMode = TagRenderMode.SelfClosing;
            hidden.Attributes["type"] = "hidden";
            hidden.Attributes["name"] = id;
            hidden.Attributes["id"] = id;
            p.AppendHtml(hidden);
        }

        private void AddTabBody(IHtmlContentBuilder p)
        {
            TagBuilder homeTab = ControlHelper.GetGenericControl(@"div", "ui active tab bottom stacked attached segment");
            homeTab.Attributes["data-tab"] = "home";
            homeTab.Attributes["id"] = "home";
            p.AppendHtml(homeTab);

            p.AppendHtml(this.GetPartySummaryTab());
            p.AppendHtml(this.GetTransactionSummaryTab());
            p.AppendHtml(this.GetAddressInfoTab());
        }

        private TagBuilder GetAddressInfoTab()
        {
            TagBuilder addressInfoDiv = ControlHelper.GetGenericControl(@"div", @"ui tab bottom stacked attached teal segment");
            addressInfoDiv.Attributes["data-tab"] = "contact-info";
            addressInfoDiv.Attributes["id"] = "addresses-and-contact-info";

            TagBuilder h3 = ControlHelper.GetGenericControl("h3", "ui header");
            h3.InnerHtml.AppendHtml("  <i class='globe icon'></i>" + Titles.AddressAndContactInfo);
            addressInfoDiv.InnerHtml.AppendHtml(h3);

            TagBuilder table = new TagBuilder("table");
            table.Attributes["class"] = "ui table segment";
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.DefaultAddress, @"AddressDiv", "div"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.ShippingAddresses, @"ShippingAddressesDiv", "div"));
            addressInfoDiv.InnerHtml.AppendHtml(table);

            return addressInfoDiv;
        }

        private TagBuilder GetPartySummaryTab()
        {
            TagBuilder partSummaryDiv = ControlHelper.GetGenericControl(@"div", @"ui tab bottom stacked attached green segment");
            partSummaryDiv.Attributes["data-tab"] = "party-summary";
            partSummaryDiv.Attributes["id"] = "party-summary";

            TagBuilder table = new TagBuilder("table");
            table.Attributes["class"] = "ui table segment";
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.PartyType, @"PartyTypeSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.EmailAddress, @"EmailAddressSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.PANNumber, @"PANNumberSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.SSTNumber, @"SSTNumberSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.CSTNumber, @"CSTNumberSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.CreditAllowed, @"CreditAllowedSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.MaximumCreditPeriod, @"MaxCreditPeriodSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.MaximumCreditAmount, @"MaxCreditAmountSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.GLHead, @"GLHeadSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.DefaultCurrency, @"DefaultCurrencySpan", @"span"));
            partSummaryDiv.InnerHtml.AppendHtml(table);

            return partSummaryDiv;
        }

        private TagBuilder GetTransactionSummaryTab()
        {
            TagBuilder transactionSummaryDiv = ControlHelper.GetGenericControl(@"div", @"ui tab bottom stacked attached red segment");
            transactionSummaryDiv.Attributes["data-tab"] = "transaction-summary";
            transactionSummaryDiv.Attributes["id"] = "transaction-summary";

            TagBuilder table = new TagBuilder("table");
            table.Attributes["class"] = "ui table segment";
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.TotalDueAmount, @"TotalDueAmountSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.TotalDueAmountCurrentOffice, @"OfficeDueAmountSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.LastPaymentDate, @"LastPaymentDateSpan", @"span"));
            table.InnerHtml.AppendHtml(ControlHelper.GetNewRow(Titles.TransactionValue, @"TransactionValueSpan", @"span"));
            transactionSummaryDiv.InnerHtml.AppendHtml(table);

            return transactionSummaryDiv;
        }
    }
}
