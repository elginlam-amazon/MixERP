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
using MixERP.Net.Core.Modules.BackOffice.Handlers;
using MixERP.Net.Core.Modules.BackOffice.Models;
using MixERP.Net.Core.Modules.BackOffice.Services.Models;
using MixERP.Net.Entities.Core;
using MixERP.Net.FrontEnd.Base.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MixERP.Net.Core.Modules.BackOffice.Services
{
    /// <summary>
    ///     Replaces the BackOffice ASMX script services (<c>Services/TaxData.asmx</c>, <c>Services/Attachments.asmx</c>,
    ///     <c>Services/OTS/OpeningInventory.asmx</c>, <c>Services/Admin/ReportWriter.asmx</c>) and the
    ///     <c>Handlers/ImageHandler.ashx</c> handler. URLs are kept verbatim; the services use the ASMX wire format of
    ///     <see cref="AsmxEndpoint" /> (<c>{"d": value}</c>, <c>500 {"Message", "StackTrace", "ExceptionType"}</c>), so the
    ///     existing jQuery callers (module scripts, StockTransactionFactory, Purchase Reorder) work unchanged. Every
    ///     endpoint requires an authenticated user (the files sat under the deny-anonymous <c>Modules/</c> folder).
    ///     The <c>DbHub</c> SignalR hub is mapped by the host (<c>app.MapHub&lt;DbHub&gt;("/signalr/dbHub")</c>).
    /// </summary>
    [CLSCompliant(false)]
    public static class BackOfficeEndpoints
    {
        private const string Root = "/Modules/BackOffice/Services/";

        /// <summary>
        ///     Maps the 11 ASMX endpoints and the ImageHandler.ashx endpoint. Call once from the host
        ///     (<c>app.MapBackOfficeEndpoints();</c>).
        /// </summary>
        public static IEndpointRouteBuilder MapBackOfficeEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            endpoints.MapBackOfficeServices();
            endpoints.MapBackOfficeImageHandler();

            return endpoints;
        }

        /// <summary>
        ///     Maps the 11 BackOffice script-service methods at <c>/Modules/BackOffice/Services/...asmx/&lt;Method&gt;</c>.
        /// </summary>
        public static IEndpointRouteBuilder MapBackOfficeServices(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            //TaxData.asmx (3 methods)
            endpoints.MapAsmx(Root + "TaxData.asmx/GetSalesTax",
                (Func<string, int, string, string, int, string, decimal, int, decimal, decimal, int, decimal>)TaxData.GetSalesTax).RequireAuthorization();
            endpoints.MapAsmx(Root + "TaxData.asmx/GetSalesTaxes",
                (Func<string, Collection<ListItem>>)TaxData.GetSalesTaxes).RequireAuthorization();
            endpoints.MapAsmx(Root + "TaxData.asmx/GetSalesTaxId",
                (Func<string, int, string, string, int, string, int, decimal, int>)TaxData.GetSalesTaxId).RequireAuthorization();

            //Attachments.asmx (3 methods)
            endpoints.MapAsmx(Root + "Attachments.asmx/DeleteAttachment",
                (Func<long, bool>)Attachments.DeleteAttachment).RequireAuthorization();
            endpoints.MapAsmx(Root + "Attachments.asmx/GetAttachments",
                (Func<string, long, IEnumerable<Attachment>>)Attachments.GetAttachments).RequireAuthorization();
            endpoints.MapAsmx(Root + "Attachments.asmx/Save",
                (Func<string, long, string, bool>)Attachments.Save).RequireAuthorization();

            //OTS/OpeningInventory.asmx
            endpoints.MapAsmx(Root + "OTS/OpeningInventory.asmx/Save",
                (Func<DateTime, string, string, string, long>)OTS.OpeningInventory.Save).RequireAuthorization();

            //Admin/ReportWriter.asmx (4 methods)
            endpoints.MapAsmx(Root + "Admin/ReportWriter.asmx/GetTable",
                (Func<string, string, string>)Admin.ReportWriter.GetTable).RequireAuthorization();
            endpoints.MapAsmx(Root + "Admin/ReportWriter.asmx/SaveReport",
                (Func<string, string, string, string, string, string, string, string, string, string>)Admin.ReportWriter.SaveReport).RequireAuthorization();
            endpoints.MapAsmx(Root + "Admin/ReportWriter.asmx/GetReports",
                (Func<IEnumerable<Report>>)Admin.ReportWriter.GetReports).RequireAuthorization();
            endpoints.MapAsmx(Root + "Admin/ReportWriter.asmx/GetDefinition",
                (Func<string, ReportDefinition>)Admin.ReportWriter.GetDefinition).RequireAuthorization();

            return endpoints;
        }
    }
}
