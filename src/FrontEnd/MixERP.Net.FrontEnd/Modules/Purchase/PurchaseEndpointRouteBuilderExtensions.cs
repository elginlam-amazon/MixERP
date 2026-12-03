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
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.FrontEnd.Base.Services;

namespace MixERP.Net.Core.Modules.Purchase
{
    /// <summary>
    ///     Replaces the Purchase module ASMX script services (Services/Entry/*.asmx). The URLs are kept verbatim and use
    ///     the ASMX wire format of <see cref="AsmxEndpoint" /> (<c>{"d": value}</c>, <c>500 {"Message", ...}</c>), so the
    ///     existing jQuery callers (scripts/entry/*.js, scripts/reorder.js) work unchanged. Every endpoint requires an
    ///     authenticated user (the services sat under the deny-anonymous Modules/ folder).
    /// </summary>
    [CLSCompliant(false)]
    public static class PurchaseEndpointRouteBuilderExtensions
    {
        public static IEndpointRouteBuilder MapPurchaseEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            endpoints.MapAsmx("/Modules/Purchase/Services/Entry/DirectPurchase.asmx/Save", (Func<DateTime, int, string, string, string, string, string, int, string, long>)Services.Entry.DirectPurchase.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Purchase/Services/Entry/GRN.asmx/Save", (Func<DateTime, int, string, string, string, string, int, string, string, long>)Services.Entry.GRN.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Purchase/Services/Entry/Order.asmx/Save", (Func<DateTime, string, string, string, string, string, long>)Services.Entry.Order.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Purchase/Services/Entry/Return.asmx/Save", (Func<long, DateTime, int, string, int, string, string, string, string, long>)Services.Entry.Return.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Purchase/Services/Entry/Reorder.asmx/Save", (Func<System.Collections.ObjectModel.Collection<Data.Models.Reorder>, bool>)Services.Entry.Reorder.Save).RequireAuthorization();

            return endpoints;
        }

        /// <summary>
        ///     The <c>Map&lt;Module&gt;Services</c> name of the MODULE CONTRACT (d); maps the same endpoints as
        ///     <see cref="MapPurchaseEndpoints" />. The host calls one of the two, once.
        /// </summary>
        public static IEndpointRouteBuilder MapPurchaseServices(this IEndpointRouteBuilder endpoints)
        {
            return endpoints.MapPurchaseEndpoints();
        }
    }
}
