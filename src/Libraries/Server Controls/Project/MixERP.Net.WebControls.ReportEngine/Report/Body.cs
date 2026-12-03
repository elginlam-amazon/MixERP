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

using System.IO;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.ReportEngine
{
    public partial class Report
    {
        /// <summary>
        ///     Ports AddReportBody: the "report" panel holding, in order, the report header (unless <see cref="NoHeader" />),
        ///     the title, top section, body contents, grids and bottom section. Report.razor renders the panel.
        /// </summary>
        private void AddReportBody()
        {
            this.header = null;

            if (!this.NoHeader)
            {
                this.header = ConfigurationHelper.GetReportParameter("HeaderPath") ?? string.Empty;
            }
        }

        private bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(this.Path))
            {
                return false;
            }

            this.reportPath = PageUtility.MapPath(this.Path);

            if (!File.Exists(this.reportPath))
            {
                return false;
            }

            return true;
        }
    }
}
