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

// ASP.NET Web Forms members split out of Conversion.cs during the .NET 10 migration.
// System.Web.UI has no .NET 10 equivalent; this file is kept for the Razor rewrite and is not compiled.

using MixERP.Net.i18n;
using Serilog;
using System;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Image = System.Drawing.Image;

namespace MixERP.Net.Common
{
    public static partial class Conversion
    {
        public static Unit TryCastUnit(object value)
        {
            if (value == null)
            {
                return new Unit();
            }

            if (value is Unit)
            {
                return (Unit) value;
            }


            return Unit.Parse(value.ToString(), CultureInfo.DefaultThreadCurrentCulture);
        }
    }
}
