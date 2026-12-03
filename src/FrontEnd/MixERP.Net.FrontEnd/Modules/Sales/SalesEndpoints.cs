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
using EntryServices = MixERP.Net.Core.Modules.Sales.Services.Entry;
using ReceiptServices = MixERP.Net.Core.Modules.Sales.Services.Receipt;

namespace MixERP.Net.Core.Modules.Sales
{
    /// <summary>
    ///     Replaces the Sales module ASMX script services (Services/Entry/*.asmx, Services/Receipt/*.asmx). The URLs are
    ///     kept verbatim and use the ASMX wire format of <see cref="AsmxEndpoint" /> (<c>{"d": value}</c>,
    ///     <c>500 {"Message", ...}</c>), so the existing jQuery callers (wwwroot/Scripts/Entry/*.js) work unchanged.
    ///     Every endpoint requires an authenticated user (the services sat under the deny-anonymous Modules/ folder).
    ///     The module registers no services (all data access is static), so there is no AddSalesServices.
    /// </summary>
    [CLSCompliant(false)]
    public static class SalesEndpoints
    {
        public static IEndpointRouteBuilder MapSalesEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            //Services/Entry
            endpoints.MapAsmx("/Modules/Sales/Services/Entry/Delivery.asmx/Save", EntryServices.Delivery.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Entry/DirectSales.asmx/Save", EntryServices.DirectSales.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Entry/Order.asmx/Save", EntryServices.Order.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Entry/Quotation.asmx/Save", EntryServices.Quotation.Save).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Entry/Return.asmx/Save", EntryServices.Return.Save).RequireAuthorization();

            //Services/Receipt/Accounts.asmx
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Accounts.asmx/GetBankAccounts", ReceiptServices.Accounts.GetBankAccounts).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Accounts.asmx/GetPaymentCards", ReceiptServices.Accounts.GetPaymentCards).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Accounts.asmx/GetMerchantFeeSetup", ReceiptServices.Accounts.GetMerchantFeeSetup).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Accounts.asmx/GetCashRepositories", ReceiptServices.Accounts.GetCashRepositories).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Accounts.asmx/GetCostCenters", ReceiptServices.Accounts.GetCostCenters).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Accounts.asmx/GetFlags", ReceiptServices.Accounts.GetFlags).RequireAuthorization();

            //Services/Receipt/Currencies.asmx
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Currencies.asmx/GetCurrencies", ReceiptServices.Currencies.GetCurrencies).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Currencies.asmx/GetExchangeRate", ReceiptServices.Currencies.GetExchangeRate).RequireAuthorization();
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/Currencies.asmx/GetHomeCurrency", ReceiptServices.Currencies.GetHomeCurrency).RequireAuthorization();

            //Services/Receipt/TransactionPosting.asmx
            endpoints.MapAsmx("/Modules/Sales/Services/Receipt/TransactionPosting.asmx/Save", ReceiptServices.TransactionPosting.Save).RequireAuthorization();

            return endpoints;
        }

        /// <summary>
        ///     Module contract (d) naming: same as <see cref="MapSalesEndpoints" />.
        /// </summary>
        public static IEndpointRouteBuilder MapSalesServices(this IEndpointRouteBuilder endpoints)
        {
            return endpoints.MapSalesEndpoints();
        }
    }
}
