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
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using MixERP.Net.Common;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Entities.Contracts;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using System;

namespace MixERP.Net.Core.Modules.Sales.Entry
{
    public partial class Return : MixERPUserControl, ITransaction
    {
        private long tranId;
        private string text;
        private string catalog;
        private int officeId;

        public Return()
        {
            // .ascx directive OverridePath="/Modules/Sales/Return.mix"
            this.OverridePath = "/Modules/Sales/Return.mix";
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            // this.Request.QueryString["TranId"] → the current URI's query (OnControlLoad runs in SetParametersAsync).
            // ParseQuery is case-insensitive like Request.QueryString; repeated keys are comma-joined like NameValueCollection.
            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(new Uri(this.Navigation.Uri).Query);
            string tranIdValue = query.TryGetValue("TranId", out StringValues value) ? value.ToString() : null;

            this.tranId = Conversion.TryCastLong(tranIdValue);

            if (this.tranId <= 0)
            {
                // Response.Redirect("~/Modules/Sales/Return.mix") ended the request: forced navigation, and the form
                // is not rendered (the markup renders it only when tranId > 0).
                MixERPPageGuard.Navigate(this.HttpContext, this.Navigation, PageUtility.ResolveUrl("~/Modules/Sales/Return.mix"));
                return;
            }

            // new StockTransactionForm { Book = TranBook.Sales, SubBook = SubTranBook.Return, Text = Titles.SalesReturn, ... }:
            // Book/SubBook and the Show* flags are literal parameters in the markup.
            this.text = Titles.SalesReturn;
            this.catalog = AppUsers.GetCurrentUserDB();
            this.officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
        }
    }
}
