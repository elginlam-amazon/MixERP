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

using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Common.Models;
using MixERP.Net.WebControls.ScrudFactory.Data;
using System.Data;
using System.Globalization;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private void BindGridView()
        {
            var limit = 10;
            var offset = 0;

            if (this.GetPageSize() != 0)
            {
                limit = this.GetPageSize();
            }

            //Formerly Page.Request["page"]; read case-insensitively from the query string of the current location.
            string page = this.GetQueryStringValue("page");

            if (page != null)
            {
                offset = (Conversion.TryCastInteger(page) - 1)*limit;
            }

            using (DataTable table = FormHelper.GetView(this.Catalog, this.ViewSchema, this.View, this.KeyColumn, limit, offset))
            {
                //DataBind materializes the header and data rows (cell text) before the table is disposed.
                this.formGridView.DataSource = table;
                this.formGridView.DataBind();
                this.formGridView.DataSource = null;
            }

            //The radios are created anew by the binding and are not checked (no posted value applies to them).
            this.selectedRadioValue = null;
        }

        private Unit GetGridViewWidth()
        {
            if (this.GridViewWidth.Value.Equals(0))
            {
                var width = Conversion.TryCastUnit(DbConfig.GetScrudParameter(this.Catalog, "GridViewDefaultWidth"));
                return width;
            }

            return this.GridViewWidth;
        }

        private void LoadGrid()
        {
            this.BindGridView();
            this.formGridViewWidth = this.GetGridViewWidth();
            this.formGridViewAttributeStyle = "white-space: nowrap;";
            this.userIdHiddenValue = this.UserId.ToString(CultureInfo.InvariantCulture);
            this.officeCodeHiddenValue = this.OfficeCode;
        }
    }
}
