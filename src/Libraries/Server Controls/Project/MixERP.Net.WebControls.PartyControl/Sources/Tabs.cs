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
        private TagBuilder GetTabs()
        {
            TagBuilder tabList = ControlHelper.GetGenericControl(@"div", @"ui tabular top attached menu");

            TagBuilder homeAnchor = ControlHelper.GetAnchor("active item", Titles.Home, "home", "home icon");
            tabList.InnerHtml.AppendHtml(homeAnchor);

            TagBuilder partySummaryAnchor = ControlHelper.GetAnchor("item", Titles.PartySummary, "party-summary", "user icon");
            tabList.InnerHtml.AppendHtml(partySummaryAnchor);

            TagBuilder transactionSummaryAnchor = ControlHelper.GetAnchor("item", Titles.TransactionSummary, "transaction-summary", "book icon");
            tabList.InnerHtml.AppendHtml(transactionSummaryAnchor);

            TagBuilder contactInfoAnchor = ControlHelper.GetAnchor("item", Titles.AddressAndContactInfo, "contact-info", "globe icon");
            tabList.InnerHtml.AppendHtml(contactInfoAnchor);

            return tabList;
        }
    }
}
