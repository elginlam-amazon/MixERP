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
using System.Globalization;

namespace MixERP.Net.Common.Models
{
    /// <summary>
    ///     A data-bound grid column definition (replaces the WebForms BoundField). Blazor table components read a
    ///     list of these to render the header and the formatted cell values.
    /// </summary>
    public sealed class GridColumn
    {
        public string DataField { get; set; }
        public string HeaderText { get; set; }
        public string DataFormatString { get; set; }
        public string HeaderCssClass { get; set; }
        public string ItemCssClass { get; set; }

        /// <summary>
        ///     Formats a cell value the way BoundField did: <c>string.Format(CultureInfo.CurrentCulture, DataFormatString, value)</c> when a
        ///     format string is set, otherwise the value's string representation. Null and DBNull render empty.
        /// </summary>
        public string FormatValue(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            if (string.IsNullOrEmpty(this.DataFormatString))
            {
                return Convert.ToString(value, CultureInfo.CurrentCulture);
            }

            return string.Format(CultureInfo.CurrentCulture, this.DataFormatString, value);
        }
    }
}
