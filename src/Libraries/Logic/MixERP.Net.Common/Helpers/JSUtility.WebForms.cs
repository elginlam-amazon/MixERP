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

// ASP.NET Web Forms members split out of JSUtility.cs during the .NET 10 migration.
// System.Web.UI has no .NET 10 equivalent; this file is kept for the Razor rewrite and is not compiled.

using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Web.UI;

namespace MixERP.Net.Common.Helpers
{
    public static partial class JSUtility
    {
        public static void AddJSReference(Page page, string resourceName, string key, Type type)
        {
            if (page != null)
            {
                string script = "<script type='text/javascript' src='" + page.Request.Url.GetLeftPart(UriPartial.Authority) + page.ClientScript.GetWebResourceUrl(type, resourceName) + "'></script>";
                PageUtility.RegisterJavascript(key, script, page, false);
            }
        }
    }
}
