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
using System.Collections.ObjectModel;
using MixERP.Net.Common;
using MixERP.Net.Entities.Core;
using MixERP.Net.Entities.Models.Transactions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MixERP.Net.WebControls.StockTransactionFactory.Helpers
{
    public static class CollectionHelper
    {
        public static Collection<Attachment> GetAttachmentCollection(string json)
        {
            Collection<Attachment> details = new Collection<Attachment>();

            if (string.IsNullOrWhiteSpace(json))
            {
                // JavaScriptSerializer returned null for an empty payload: no attachments.
                return details;
            }

            JArray result = Parse(json) as JArray;

            if (result != null)
            {
                foreach (JToken item in result)
                {
                    Attachment detail = new Attachment();
                    detail.Comment = GetString(item["Comment"]);
                    detail.FilePath = GetString(item["FilePath"]);
                    detail.OriginalFileName = GetString(item["OriginalFileName"]);
                    details.Add(detail);
                }
            }

            return details;
        }

        public static Collection<StockDetail> GetStockMasterDetailCollection(string json, int storeId)
        {
            if (json == null)
            {
                // Same failure as JavaScriptSerializer.Deserialize(null).
                throw new ArgumentNullException(nameof(json));
            }

            Collection<StockDetail> details = new Collection<StockDetail>();
            JToken result = Parse(json);

            foreach (JToken item in result)
            {
                StockDetail detail = new StockDetail();
                detail.ItemCode = GetString(item[0]);
                detail.Quantity = Conversion.TryCastInteger(GetValue(item[2]));
                detail.UnitName = GetString(item[3]);
                detail.Price = Conversion.TryCastDecimal(GetValue(item[4]));
                detail.Discount = Conversion.TryCastDecimal(GetValue(item[6]));
                detail.ShippingCharge = Conversion.TryCastDecimal(GetValue(item[7]));
                detail.TaxForm = GetString(item[9]);
                detail.Tax = Conversion.TryCastDecimal(GetValue(item[10]));
                detail.StoreId = storeId;
                details.Add(detail);
            }

            return details;
        }

        private static JToken Parse(string json)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                DateParseHandling = DateParseHandling.None,

                // JavaScriptSerializer produced decimal for non-integer numbers; keep that (no double rounding).
                FloatParseHandling = FloatParseHandling.Decimal
            };

            return JsonConvert.DeserializeObject<JToken>(json, settings);
        }

        private static object GetValue(JToken token)
        {
            JValue value = token as JValue;
            return value == null ? null : value.Value;
        }

        private static string GetString(JToken token)
        {
            object value = GetValue(token);

            if (value == null)
            {
                return null;
            }

            return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
