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
using JournalVoucherService = MixERP.Net.Core.Modules.Finance.Services.Entry.JournalVoucher;

namespace MixERP.Net.Core.Modules.Finance
{
    /// <summary>
    ///     Replaces the five Finance ASMX script services (<c>Services/*.asmx</c>, <c>Services/Entry/JournalVoucher.asmx</c>;
    ///     23 web methods). The URLs are kept verbatim and use the ASMX wire format of <see cref="AsmxEndpoint" />
    ///     (<c>{"d": value}</c>, <c>500 {"Message", ...}</c>), so the existing jQuery callers (module scripts,
    ///     StockTransactionFactory's <c>AccountData.asmx/GetCostCenters</c>) work unchanged. Every endpoint requires an
    ///     authenticated user (the services sat under the deny-anonymous <c>Modules/</c> folder).
    ///     Host wiring (MODULE WIRING POINT, after <c>UseAuthorization</c>/<c>UseSession</c>):
    ///     <code>
    ///     app.MapFinanceEndpoints();
    ///     app.MapHub&lt;MixERP.Net.Core.Modules.Finance.Hubs.DayOperationHub&gt;(FinanceServiceEndpoints.DayOperationHubPath);
    ///     </code>
    /// </summary>
    [CLSCompliant(false)]
    public static class FinanceServiceEndpoints
    {
        /// <summary>
        ///     The hub URL used by the host's <c>signalr-hubs.js</c> façade for <c>$.connection.dayOperationHub</c>.
        /// </summary>
        public const string DayOperationHubPath = "/signalr/dayOperationHub";

        private const string AccountDataUrl = "/Modules/Finance/Services/AccountData.asmx/";
        private const string CurrencyDataUrl = "/Modules/Finance/Services/CurrencyData.asmx/";
        private const string EODOperationUrl = "/Modules/Finance/Services/EODOperation.asmx/";
        private const string JournalVoucherUrl = "/Modules/Finance/Services/Entry/JournalVoucher.asmx/";
        private const string TransactionsUrl = "/Modules/Finance/Services/Transactions.asmx/";

        /// <summary>
        ///     All Finance module endpoints (the 23 former ASMX methods). The <c>DayOperationHub</c> is mapped by the host
        ///     at <see cref="DayOperationHubPath" />.
        /// </summary>
        public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            return endpoints.MapFinanceServices();
        }

        /// <summary>
        ///     Maps the 23 former ASMX web methods at their original URLs.
        /// </summary>
        public static IEndpointRouteBuilder MapFinanceServices(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            //AccountData.asmx (12)
            endpoints.MapAsmx(AccountDataUrl + "AccountNumberExists", Services.AccountData.AccountNumberExists).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "CashRepositoryCodeExists", Services.AccountData.CashRepositoryCodeExists).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetAccounts", Services.AccountData.GetAccounts).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetCashRepositories", Services.AccountData.GetCashRepositories).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetCashRepositoriesByAccountNumber", Services.AccountData.GetCashRepositoriesByAccountNumber).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetCashRepositoryBalance", Services.AccountData.GetCashRepositoryBalance).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetCostCenters", Services.AccountData.GetCostCenters).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetCurrencies", Services.AccountData.GetCurrencies).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "GetCurrenciesByAccountNumber", Services.AccountData.GetCurrenciesByAccountNumber).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "HasBalance", Services.AccountData.HasBalance).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "IsCashAccount", Services.AccountData.IsCashAccount).RequireAuthorization();
            endpoints.MapAsmx(AccountDataUrl + "ListAccounts", Services.AccountData.ListAccounts).RequireAuthorization();

            //CurrencyData.asmx (4)
            endpoints.MapAsmx(CurrencyDataUrl + "GetExchangeCurrencies", Services.CurrencyData.GetExchangeCurrencies).RequireAuthorization();
            endpoints.MapAsmx(CurrencyDataUrl + "GetExchangeRates", Services.CurrencyData.GetExchangeRates).RequireAuthorization();
            endpoints.MapAsmx(CurrencyDataUrl + "GetModules", Services.CurrencyData.GetModules).RequireAuthorization();
            endpoints.MapAsmx(CurrencyDataUrl + "SaveExchangeRates", Services.CurrencyData.SaveExchangeRates).RequireAuthorization();

            //EODOperation.asmx (2)
            endpoints.MapAsmx(EODOperationUrl + "InitializeEODOperation", Services.EODOperation.InitializeEODOperation).RequireAuthorization();
            endpoints.MapAsmx(EODOperationUrl + "StartNewDay", Services.EODOperation.StartNewDay).RequireAuthorization();

            //Entry/JournalVoucher.asmx (1)
            endpoints.MapAsmx(JournalVoucherUrl + "Save", JournalVoucherService.Save).RequireAuthorization();

            //Transactions.asmx (4)
            endpoints.MapAsmx(TransactionsUrl + "Approve", Services.Transactions.Approve).RequireAuthorization();
            endpoints.MapAsmx(TransactionsUrl + "GetExchangeRate", Services.Transactions.GetExchangeRate).RequireAuthorization();
            endpoints.MapAsmx(TransactionsUrl + "Reject", Services.Transactions.Reject).RequireAuthorization();
            endpoints.MapAsmx(TransactionsUrl + "Reconcile", Services.Transactions.Reconcile).RequireAuthorization();

            return endpoints;
        }
    }
}
