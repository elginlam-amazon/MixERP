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
using MixERP.Net.FrontEnd.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MixERP.Net.Core.Modules.Sales.Reports
{
    public partial class DirectSalesInvoiceReport : MixERPUserControl
    {
        private Collection<Collection<KeyValuePair<string, object>>> lists;

        public DirectSalesInvoiceReport()
        {
            // .ascx directive: MasterPageId="MixERPReportMaster.Master" RemoveTheme="true"
            this.MasterPageId = "MixERPReportMaster.Master";
            this.RemoveTheme = true;
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            // this.Page.Request["TranId"]: the raw query value (null when missing; case-insensitive, multiple values
            // comma-joined).
            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(new Uri(this.Navigation.Uri).Query);
            string tranId = query.TryGetValue("TranId", out StringValues value) ? value.ToString() : null;

            // The original added the same pair twice to the list (kept).
            Collection<KeyValuePair<string, object>> list = new Collection<KeyValuePair<string, object>>();
            list.Add(new KeyValuePair<string, object>("@transaction_master_id", tranId));
            list.Add(new KeyValuePair<string, object>("@transaction_master_id", tranId));

            // report.AddParameterToCollection(list) was called twice (one collection per call): the order is kept.
            this.lists = new Collection<Collection<KeyValuePair<string, object>>>();
            this.lists.Add(list);
            this.lists.Add(list);
        }
    }
}
