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

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Entities;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using System;
using System.Collections.Generic;

namespace MixERP.Net.Core.Modules.Sales.Confirmation
{
    public partial class DirectSales : TransactionCheckListControl
    {
        private string viewReportButtonText;
        private string emailReportButtonText;
        private string customerReportButtonText;
        private string text;
        private string partyEmailAddress;
        private int userId;
        private bool restrictedTransactionMode;

        public DirectSales()
        {
            // .ascx directive OverridePath="/Modules/Sales/DirectSales.mix"
            this.OverridePath = "/Modules/Sales/DirectSales.mix";
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            // this.Request["TranId"]: read from the current URI (case-insensitive, multiple values comma-joined).
            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(new Uri(this.Navigation.Uri).Query);
            string tranId = query.TryGetValue("TranId", out StringValues value) ? value.ToString() : null;
            long transactionMasterId = Conversion.TryCastLong(tranId);

            this.viewReportButtonText = Titles.ViewThisInvoice;
            this.emailReportButtonText = Titles.EmailThisInvoice;
            this.customerReportButtonText = Titles.ViewCustomerCopy;
            this.text = Titles.DirectSales;
            this.partyEmailAddress = Data.Helpers.Parties.GetEmailAddress(AppUsers.GetCurrentUserDB(),
                TranBook.Sales, SubTranBook.Direct, transactionMasterId);
            this.userId = AppUsers.GetCurrent().View.UserId.ToInt();
            this.restrictedTransactionMode = this.IsRestrictedMode;
        }
    }
}
