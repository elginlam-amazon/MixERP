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

using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common.Helpers;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using System;
using System.Collections.Generic;

namespace MixERP.Net.Core.Modules.Sales.Setup
{
    public partial class PaymentTerms : MixERPUserControl
    {
        private string keyColumn;
        private string tableSchema;
        private string table;
        private string viewSchema;
        private string view;
        private string text;
        private string displayFields;
        private string displayViews;

        public override void OnControlLoad(object sender, EventArgs e)
        {
            this.keyColumn = "payment_term_id";
            this.tableSchema = "core";
            this.table = "payment_terms";
            this.viewSchema = "core";
            this.view = "payment_term_scrud_view";
            this.text = Titles.PaymentTerms;

            this.displayFields = GetDisplayFields();
            this.displayViews = GetDisplayViews();
        }

        private static string GetDisplayFields()
        {
            List<string> displayFields = new List<string>();
            ScrudHelper.AddDisplayField(displayFields, "core.frequencies.frequency_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "FrequencyDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.late_fee.late_fee_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "LateFeeDisplayField"));
            return string.Join(",", displayFields);
        }

        private static string GetDisplayViews()
        {
            List<string> displayViews = new List<string>();
            ScrudHelper.AddDisplayView(displayViews, "core.frequencies.frequency_id", "core.frequencies");
            ScrudHelper.AddDisplayView(displayViews, "core.late_fee.late_fee_id", "core.late_fee_scrud_view");
            return string.Join(",", displayViews);
        }
    }
}
