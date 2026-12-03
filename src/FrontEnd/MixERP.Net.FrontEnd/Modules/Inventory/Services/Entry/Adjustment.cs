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
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Core.Modules.Inventory.Data.Helpers;
using MixERP.Net.Core.Modules.Inventory.Data.Transactions;
using MixERP.Net.Entities;
using MixERP.Net.Entities.Models.Transactions;
using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using Serilog;
using System;
using System.Collections.ObjectModel;
using Newtonsoft.Json.Linq;
using System.Globalization;

namespace MixERP.Net.Core.Modules.Inventory.Services.Entry
{
    /// <summary>
    ///     Was Services/Entry/Adjustment.asmx (ScriptService). Mapped at /Modules/Inventory/Services/Entry/Adjustment.asmx/Save by
    ///     <see cref="MixERP.Net.Core.Modules.Inventory.InventoryEndpoints" />.
    /// </summary>
    public static class Adjustment
    {
        public static long Save(DateTime valueDate, string referenceNumber, string statementReference, string models)
        {
            try
            {
                Collection<StockAdjustmentDetail> stockAdjustmentModels = GetModels(models);
                foreach (StockAdjustmentDetail model in stockAdjustmentModels)
                {
                    if (model.TransferTypeEnum == TransactionTypeEnum.Credit)
                    {
                        decimal existingQuantity = Items.CountItemInStock(AppUsers.GetCurrentUserDB(), model.ItemCode, model.UnitName, model.StoreName);

                        if (existingQuantity < model.Quantity)
                        {
                            throw new MixERPException(string.Format(CultureInfo.CurrentCulture, Errors.InsufficientStockWarning, Conversion.TryCastInteger(existingQuantity), model.UnitName, model.ItemName));
                        }
                    }
                }

                int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
                int userId = AppUsers.GetCurrent().View.UserId.ToInt();
                long loginId = AppUsers.GetCurrent().View.LoginId.ToLong();

                return StockAdjustment.Add(AppUsers.GetCurrentUserDB(), officeId, userId, loginId, valueDate, referenceNumber, statementReference, stockAdjustmentModels);
            }
            catch (Exception ex)
            {
                Log.Warning("Could not save inventory adjustment entry. {Exception}", ex);
                throw;
            }
        }

        private static Collection<StockAdjustmentDetail> GetModels(string json)
        {
            Collection<StockAdjustmentDetail> models = new Collection<StockAdjustmentDetail>();

            JArray result = JsonRows.Parse(json);

            foreach (JToken item in result)
            {
                StockAdjustmentDetail detail = new StockAdjustmentDetail();
                const TransactionTypeEnum typeEnum = TransactionTypeEnum.Credit;

                detail.TransferTypeEnum = typeEnum;
                detail.StoreName = Conversion.TryCastString(JsonRows.Member(item, "StoreName"));
                detail.ItemCode = Conversion.TryCastString(JsonRows.Member(item, "ItemCode"));
                detail.ItemName = Conversion.TryCastString(JsonRows.Member(item, "ItemName"));
                detail.UnitName = Conversion.TryCastString(JsonRows.Member(item, "UnitName"));
                detail.Quantity = Conversion.TryCastInteger(JsonRows.Member(item, "Quantity"));

                models.Add(detail);
            }

            return models;
        }
    }
}