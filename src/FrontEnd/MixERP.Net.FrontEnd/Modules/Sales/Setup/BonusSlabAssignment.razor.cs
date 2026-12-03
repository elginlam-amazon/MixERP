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
    public partial class BonusSlabAssignment : MixERPUserControl
    {
        private string keyColumn;
        private string tableSchema;
        private string table;
        private string viewSchema;
        private string view;
        private string displayFields;
        private string displayViews;
        private string text;

        public override void OnControlLoad(object sender, EventArgs e)
        {
            this.keyColumn = "salesperson_bonus_setup_id";
            this.tableSchema = "core";
            this.table = "salesperson_bonus_setups";
            this.viewSchema = "core";
            this.view = "salesperson_bonus_setup_scrud_view";
            this.displayFields = GetDisplayFields();
            this.displayViews = GetDisplayViews();
            this.text = Titles.AgentBonusSlabAssignment;
        }

        private static string GetDisplayFields()
        {
            List<string> displayFields = new List<string>();
            ScrudHelper.AddDisplayField(displayFields, "core.bonus_slabs.bonus_slab_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "BonusSlabDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.salespersons.salesperson_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "SalespersonDisplayField"));
            return string.Join(",", displayFields);
        }

        private static string GetDisplayViews()
        {
            List<string> displayViews = new List<string>();
            ScrudHelper.AddDisplayView(displayViews, "core.bonus_slabs.bonus_slab_id", "core.bonus_slab_scrud_view");
            ScrudHelper.AddDisplayView(displayViews, "core.salespersons.salesperson_id", "core.salesperson_scrud_view");
            return string.Join(",", displayViews);
        }
    }
}
