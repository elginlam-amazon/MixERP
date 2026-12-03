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

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.FrontEnd.Base.Services;

namespace MixERP.Net.FrontEnd.Services
{
    /// <summary>
    ///     Replaces the five host ASMX script services (Services/*.asmx). The URLs are kept verbatim and use the
    ///     ASMX wire format of <see cref="AsmxEndpoint" /> (<c>{"d": value}</c>, <c>500 {"Message", ...}</c>).
    /// </summary>
    [System.CLSCompliant(false)]
    public static class ServiceEndpoints
    {
        public static IEndpointRouteBuilder MapFrontEndServices(this IEndpointRouteBuilder endpoints)
        {
            //User-scoped data: authorization required (hardening; anonymous calls never had a meaningful result).
            endpoints.MapAsmx("/Services/Checklists.asmx/GetFirstSteps", Checklists.GetFirstSteps).RequireAuthorization();
            endpoints.MapAsmx("/Services/Menu.asmx/GetMenus", Menu.GetMenus).RequireAuthorization();

            //Sign-in and installation run before a user is signed in.
            endpoints.MapAsmx("/Services/User.asmx/Authenticate", User.Authenticate).AllowAnonymous();
            endpoints.MapAsmx("/Services/Install.asmx/SaveOffice", Install.SaveOffice).AllowAnonymous();
            endpoints.MapAsmx("/Services/Office.asmx/GetOffices", Office.GetOffices).AllowAnonymous();

            return endpoints;
        }
    }
}
