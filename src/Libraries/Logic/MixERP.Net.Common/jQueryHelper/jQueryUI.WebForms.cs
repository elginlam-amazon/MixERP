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

// ASP.NET Web Forms members split out of jQueryUI.cs during the .NET 10 migration.
// System.Web.UI has no .NET 10 equivalent; this file is kept for the Razor rewrite and is not compiled.

using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web;
using System.Web.UI;

namespace MixERP.Net.Common.jQueryHelper
{

    public static partial class jQueryUI
    {
        public static void AddjQueryUIDatePicker(Page p, string controlId, DateTime? minDate, DateTime? maxDate)
        {
            if (string.IsNullOrWhiteSpace(controlId))
            {
                return;
            }

            if (p == null)
            {
                p = HttpContext.Current.Handler as Page;
            }

            string script = GetDatePickerScript(controlId, minDate, maxDate);

            PageUtility.RegisterJavascript("datePicker_" + controlId + RandomNumber().ToString(CultureInfo.InvariantCulture), script, p, true);
        }

    }
}
