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

using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Core.Modules.Inventory.Data.Domains;
using MixERP.Net.Core.Modules.Inventory.Data.Helpers;
using MixERP.Net.Entities.Core;
using MixERP.Net.Entities.Office;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.Linq;

namespace MixERP.Net.Core.Modules.Inventory.Services
{
    /// <summary>
    ///     Was Services/ItemData.asmx (ScriptService). Mapped at /Modules/Inventory/Services/ItemData.asmx/&lt;Method&gt;
    ///     by <see cref="MixERP.Net.Core.Modules.Inventory.InventoryEndpoints" />. Used by the Inventory pages, StockAdjustmentFactory (FormView) and
    ///     StockTransactionFactory (Sales/Purchase entry forms).
    /// </summary>
    public static class ItemData
    {
        public static decimal CountItemInStock(string itemCode, int unitId, int storeId)
        {
            return Items.CountItemInStock(AppUsers.GetCurrentUserDB(), itemCode, unitId, storeId);
        }

        public static Collection<ListItem> GetAgents()
        {
            Collection<ListItem> values = new Collection<ListItem>();


            foreach (Salesperson salesperson in Salespersons.GetSalespersons(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new ListItem(salesperson.SalespersonName,
                    salesperson.SalespersonId.ToString(DateTimeFormatInfo.InvariantInfo)));
            }

            return values;
        }

        public static string GetItemCodeByItemId(int itemId)
        {
            return Items.GetItemCodeByItemId(AppUsers.GetCurrentUserDB(), itemId);
        }

        public static Collection<SalesItem> GetItems(string tranBook)
        {
            if (string.IsNullOrWhiteSpace(tranBook))
            {
                return new Collection<SalesItem>();
            }

            if (tranBook.ToUpperInvariant().Equals("SALES"))
            {
                return GetItems();
            }

            return GetStockItems();
        }

        public static Collection<ListItem> GetPaymentTerms()
        {
            Collection<ListItem> values = new Collection<ListItem>();

            foreach (PaymentTerm paymentTerm in PaymentTerms.GetPaymentTerms(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new ListItem(paymentTerm.PaymentTermName,
                    paymentTerm.PaymentTermId.ToString(CultureInfo.InvariantCulture)));
            }

            return values;
        }

        public static decimal GetPrice(string tranBook, string itemCode, string partyCode, int priceTypeId, int unitId)
        {
            decimal price = 0;

            if (string.IsNullOrWhiteSpace(itemCode))
            {
                return 0;
            }

            switch (tranBook)
            {
                case "Sales":
                    price = Items.GetItemSellingPrice(AppUsers.GetCurrentUserDB(), itemCode, partyCode, priceTypeId,
                        unitId);
                    break;

                case "Purchase":
                    price = Items.GetItemCostPrice(AppUsers.GetCurrentUserDB(), itemCode, partyCode, unitId);
                    break;
            }

            return price;
        }

        public static Collection<ListItem> GetPriceTypes()
        {
            Collection<ListItem> values = new Collection<ListItem>();


            foreach (PriceType priceType in PriceTypes.GetPriceTypes(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new ListItem(priceType.PriceTypeName,
                    priceType.PriceTypeId.ToString(CultureInfo.InvariantCulture)));
            }

            return values;
        }

        public static Collection<ListItem> GetShippers()
        {
            Collection<ListItem> values = new Collection<ListItem>();

            foreach (Shipper shipper in Shippers.GetShippers(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new ListItem(shipper.CompanyName, shipper.ShipperId.ToString(CultureInfo.InvariantCulture)));
            }

            return values;
        }

        public static Collection<ListItem> GetStores()
        {
            int userId = AppUsers.GetCurrent().View.UserId.ToInt();
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            Collection<ListItem> values = new Collection<ListItem>();

            IEnumerable<Store> stores = Stores.GetStores(AppUsers.GetCurrentUserDB(), officeId, userId);

            foreach (Store store in stores)
            {
                values.Add(new ListItem(store.StoreName, store.StoreId.ToString(CultureInfo.InvariantCulture)));
            }

            return values;
        }

        public static decimal GetTaxRate(string itemCode)
        {
            return Items.GetTaxRate(AppUsers.GetCurrentUserDB(), itemCode);
        }

        public static Collection<ListItem> GetUnits(string itemCode)
        {
            Collection<ListItem> values = new Collection<ListItem>();

            using (DataTable table = Units.GetUnitViewByItemCode(AppUsers.GetCurrentUserDB(), itemCode))
            {
                foreach (DataRow dr in table.Rows)
                {
                    values.Add(new ListItem(dr["unit_name"].ToString(), dr["unit_id"].ToString()));
                }

                return values;
            }
        }

        public static bool IsStockItem(string itemCode)
        {
            return Items.IsStockItem(AppUsers.GetCurrentUserDB(), itemCode);
        }

        public static bool ItemCodeExists(string itemCode)
        {
            return Items.ItemExistsByCode(AppUsers.GetCurrentUserDB(), itemCode);
        }

        public static bool UnitNameExists(string unitName)
        {
            return Units.UnitExistsByName(AppUsers.GetCurrentUserDB(), unitName);
        }

        public static IEnumerable<DbGetCompoundItemDetailsResult> GetCompoundItemDetails(string compoundItemCode,
            string salesTaxCode, string tranBook, int storeId, string partyCode, int priceTypeId)
        {
            //Materialized here so that a database error surfaces inside the handler (500 {"Message"} envelope),
            //not while the response is being serialized.
            return Items.GetCompoundItemDetails(AppUsers.GetCurrentUserDB(), compoundItemCode, salesTaxCode, tranBook,
                storeId, partyCode, priceTypeId).ToList();
        }

        private static Collection<SalesItem> GetItems()
        {
            Collection<SalesItem> values = new Collection<SalesItem>();

            foreach (Item item in Items.GetItems(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new SalesItem
                {
                    ItemId = item.ItemId,
                    ItemCode = item.ItemCode,
                    ItemName = item.ItemName,
                    IsCompoundItem = false
                });
            }

            foreach (CompoundItem item in Items.GetCompoundItems(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new SalesItem
                {
                    ItemId = item.CompoundItemId,
                    ItemCode = item.CompoundItemCode,
                    ItemName = item.CompoundItemName,
                    IsCompoundItem = true
                });
            }

            return values;
        }

        private static Collection<SalesItem> GetStockItems()
        {
            Collection<SalesItem> values = new Collection<SalesItem>();

            foreach (Item item in Items.GetStockItems(AppUsers.GetCurrentUserDB()))
            {
                values.Add(new SalesItem
                {
                    ItemId = item.ItemId,
                    ItemCode = item.ItemCode,
                    ItemName = item.ItemName,
                    IsCompoundItem = false
                });
            }

            return values;
        }
    }
}
