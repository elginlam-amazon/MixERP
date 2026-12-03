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
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.Core.Modules.Inventory.Data.Domains;
using MixERP.Net.Entities.Core;
using MixERP.Net.Entities.Transactions;
using MixERP.Net.Core.Modules.Inventory.Services;
using MixERP.Net.FrontEnd.Base.Services;

namespace MixERP.Net.Core.Modules.Inventory
{
    /// <summary>
    ///     Replaces the Inventory module ASMX script services (Services/*.asmx, Services/Entry/*.asmx). The URLs are kept
    ///     verbatim and use the ASMX wire format of <see cref="AsmxEndpoint" /> (<c>{"d": value}</c>,
    ///     <c>500 {"Message", "StackTrace", "ExceptionType"}</c>), so the existing jQuery callers (module scripts,
    ///     StockAdjustmentFactory, StockTransactionFactory, PartyControl) work unchanged. Every endpoint requires an
    ///     authenticated user (the services sat under the deny-anonymous Modules/ folder).
    /// </summary>
    [CLSCompliant(false)]
    public static class InventoryEndpoints
    {
        private const string Root = "/Modules/Inventory/Services/";

        /// <summary>
        ///     Maps the 29 Inventory script-service methods. Call once from the host (<c>app.MapInventoryEndpoints();</c>).
        /// </summary>
        public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            //ItemData.asmx (15 methods)
            endpoints.MapAsmx(Root + "ItemData.asmx/CountItemInStock", (Func<string, int, int, decimal>)Services.ItemData.CountItemInStock).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetAgents", (Func<Collection<ListItem>>)Services.ItemData.GetAgents).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetItemCodeByItemId", (Func<int, string>)Services.ItemData.GetItemCodeByItemId).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetItems", (Func<string, Collection<SalesItem>>)Services.ItemData.GetItems).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetPaymentTerms", (Func<Collection<ListItem>>)Services.ItemData.GetPaymentTerms).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetPrice", (Func<string, string, string, int, int, decimal>)Services.ItemData.GetPrice).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetPriceTypes", (Func<Collection<ListItem>>)Services.ItemData.GetPriceTypes).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetShippers", (Func<Collection<ListItem>>)Services.ItemData.GetShippers).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetStores", (Func<Collection<ListItem>>)Services.ItemData.GetStores).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetTaxRate", (Func<string, decimal>)Services.ItemData.GetTaxRate).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetUnits", (Func<string, Collection<ListItem>>)Services.ItemData.GetUnits).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/IsStockItem", (Func<string, bool>)Services.ItemData.IsStockItem).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/ItemCodeExists", (Func<string, bool>)Services.ItemData.ItemCodeExists).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/UnitNameExists", (Func<string, bool>)Services.ItemData.UnitNameExists).RequireAuthorization();
            endpoints.MapAsmx(Root + "ItemData.asmx/GetCompoundItemDetails", (Func<string, string, string, int, string, int, IEnumerable<DbGetCompoundItemDetailsResult>>)Services.ItemData.GetCompoundItemDetails).RequireAuthorization();

            //PartyData.asmx (6 methods)
            endpoints.MapAsmx(Root + "PartyData.asmx/GetAddressByPartyCode", (Func<string, Collection<ListItem>>)Services.PartyData.GetAddressByPartyCode).RequireAuthorization();
            endpoints.MapAsmx(Root + "PartyData.asmx/GetParties", (Func<Collection<ListItem>>)Services.PartyData.GetParties).RequireAuthorization();
            endpoints.MapAsmx(Root + "PartyData.asmx/GetPartyCodeByPartyId", (Func<int, string>)Services.PartyData.GetPartyCodeByPartyId).RequireAuthorization();
            endpoints.MapAsmx(Root + "PartyData.asmx/GetPartyDue", (Func<string, DbGetPartyTransactionSummaryResult>)Services.PartyData.GetPartyDue).RequireAuthorization();
            endpoints.MapAsmx(Root + "PartyData.asmx/GetPartyView", (Func<string, PartyView>)Services.PartyData.GetPartyView).RequireAuthorization();
            endpoints.MapAsmx(Root + "PartyData.asmx/GetShippingAddresses", (Func<string, IEnumerable<ShippingAddress>>)Services.PartyData.GetShippingAddresses).RequireAuthorization();

            //TransferAcknowledgement.asmx, TransferAuthorization.asmx
            endpoints.MapAsmx(Root + "TransferAcknowledgement.asmx/Receive", (Func<long, long>)Services.TransferAcknowledgement.Receive).RequireAuthorization();
            endpoints.MapAsmx(Root + "TransferAuthorization.asmx/Authorize", (Func<long, string>)Services.TransferAuthorization.Authorize).RequireAuthorization();
            endpoints.MapAsmx(Root + "TransferAuthorization.asmx/Reject", (Func<long, string>)Services.TransferAuthorization.Reject).RequireAuthorization();

            //Entry/*.asmx
            endpoints.MapAsmx(Root + "Entry/Adjustment.asmx/Save", (Func<DateTime, string, string, string, long>)Services.Entry.Adjustment.Save).RequireAuthorization();
            endpoints.MapAsmx(Root + "Entry/Transfer.asmx/Save", (Func<DateTime, string, string, string, long>)Services.Entry.Transfer.Save).RequireAuthorization();
            endpoints.MapAsmx(Root + "Entry/TransferDelivery.asmx/Save", (Func<DateTime, string, string, long, int, int, string, long>)Services.Entry.TransferDelivery.Save).RequireAuthorization();
            endpoints.MapAsmx(Root + "Entry/TransferDelivery.asmx/GetModel", (Func<long, IEnumerable<StockTransferDeliveryModel>>)Services.Entry.TransferDelivery.GetModel).RequireAuthorization();
            endpoints.MapAsmx(Root + "Entry/TransferRequest.asmx/Save", (Func<DateTime, string, string, string, long>)Services.Entry.TransferRequest.Save).RequireAuthorization();

            return endpoints;
        }

        /// <summary>
        ///     Module contract (d) naming (<c>Map&lt;Module&gt;Services</c>): same as <see cref="MapInventoryEndpoints" />.
        ///     Call only one of the two.
        /// </summary>
        public static IEndpointRouteBuilder MapInventoryServices(this IEndpointRouteBuilder endpoints)
        {
            return endpoints.MapInventoryEndpoints();
        }
    }
}
