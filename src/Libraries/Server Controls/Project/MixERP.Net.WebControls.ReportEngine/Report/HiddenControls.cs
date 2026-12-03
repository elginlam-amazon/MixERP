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

namespace MixERP.Net.WebControls.ReportEngine
{
    public partial class Report
    {
        /// <summary>
        ///     Ports AddHiddenControls: the "ReportHidden" and "ReportTitleHidden" hidden fields rendered by Report.razor.
        ///     ReportHidden never receives a value; ReportTitleHidden receives the report title in InitializeReport.
        /// </summary>
        private void AddHiddenControls()
        {
            if (this.reportHiddenValue == null)
            {
                this.reportHiddenValue = string.Empty;
            }

            if (this.reportTitleHiddenValue == null)
            {
                this.reportTitleHiddenValue = string.Empty;
            }
        }

        /// <summary>
        ///     A HiddenField omits the value attribute when its value is empty.
        /// </summary>
        private static string GetHiddenFieldValue(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }
    }
}
