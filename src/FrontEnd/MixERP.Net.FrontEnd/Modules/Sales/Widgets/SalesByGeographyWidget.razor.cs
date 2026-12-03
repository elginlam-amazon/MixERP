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
using System.Linq;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Core.Modules.Sales.Data.Reports;
using MixERP.Net.Entities.Transactions;
using MixERP.Net.Framework.Controls;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.Core.Modules.Sales.Widgets
{
    [WidgetSource("/Modules/Sales/Widgets/SalesByGeographyWidget.ascx")]
    public partial class SalesByGeographyWidget : MixERPWidget
    {
        private string header;
        private IEnumerable<SalesByCountryView> salesByCountry;

        public override void OnControlLoad(object sender, EventArgs e)
        {
            this.CreateGridView();
            this.CreateWidget();
        }

        private void CreateGridView()
        {
            // grid.ID = "SalesByGeographyGridView"; grid.CssClass = "initially hidden"; DataBind (see the markup).
            // DataBind() enumerated the query once, here; materialize it so the render does not query again.
            IEnumerable<SalesByCountryView> result = SalesByGeography.GetSalesByCountry(AppUsers.GetCurrentUserDB());
            this.salesByCountry = result == null ? null : result.ToList();
        }

        private void CreateWidget()
        {
            // header.InnerText = Titles.WorldSalesStatistics (encoded by Razor, as InnerText was).
            this.header = Titles.WorldSalesStatistics;
        }
    }
}
