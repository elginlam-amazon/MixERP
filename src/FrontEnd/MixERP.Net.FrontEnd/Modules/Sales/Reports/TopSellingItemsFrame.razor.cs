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

using MixERP.Net.FrontEnd.Base;
using System;

namespace MixERP.Net.Core.Modules.Sales.Reports
{
    public partial class TopSellingItemsFrame : MixERPUserControl
    {
        public TopSellingItemsFrame()
        {
            // .ascx directive: MasterPageId="MixERPReportMaster.Master" RemoveTheme="true"
            this.MasterPageId = "MixERPReportMaster.Master";
            this.RemoveTheme = true;
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            // The original created the WebReport here (AutoInitialize = true, NoHeader = true,
            // Path = "~/Modules/Sales/Reports/Source/TopSellingProductsOfAllTime.xml") and added it to the control
            // tree; that report is now declared in TopSellingItemsFrame.razor with the same values. It takes no
            // report parameters, so there is no other state to build.
        }
    }
}
