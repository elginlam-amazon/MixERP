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

using System;
using System.Collections.Generic;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Framework.Controls;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.Core.Modules.Sales.Widgets
{
    [WidgetSource("/Modules/Sales/Widgets/CurrentOfficeSalesByMonthWidget.ascx")]
    public partial class CurrentOfficeSalesByMonthWidget : MixERPWidget
    {
        private IList<string[]> rows;
        private string title;

        public override AccessLevel AccessLevel
        {
            get { return AccessLevel.PolicyBased; }
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            string catalog = AppUsers.GetCurrentUserDB();

            // asp:Literal (Mode=Transform) wrote the text as is.
            this.title = Titles.SalesByMonthInThousands;

            this.rows = SalesByMonthColumns.GetRows(Data.Reports.SalesByMonth.GetSalesByOffice(catalog, officeId));
        }
    }
}
