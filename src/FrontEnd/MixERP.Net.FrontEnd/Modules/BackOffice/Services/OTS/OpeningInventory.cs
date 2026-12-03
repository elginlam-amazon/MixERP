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
using MixERP.Net.Entities.Transactions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.IO;

namespace MixERP.Net.Core.Modules.BackOffice.Services.OTS
{
    /// <summary>
    ///     Was <c>Services/OTS/OpeningInventory.asmx</c> (ScriptService). Mapped at
    ///     <c>/Modules/BackOffice/Services/OTS/OpeningInventory.asmx/Save</c> by <see cref="BackOfficeEndpoints.MapBackOfficeServices" />.
    /// </summary>
    /// <remarks>
    ///     <c>valueDate</c>: the client posts <c>JSON.stringify(parseDate(...))</c> (an ISO-8601 UTC string). The ASMX
    ///     binder converted it with <c>DateTime.Parse</c> (invariant culture) to server-local time; the shared
    ///     <c>AsmxEndpoint</c> binds DateTime parameters through <c>MicrosoftDateTimeConverter</c>, which performs the same
    ///     <c>DateTime.Parse(text, CultureInfo.InvariantCulture)</c> (and also accepts <c>"\/Date(ms)\/"</c>), so no
    ///     parse adapter is needed.
    /// </remarks>
    public static class OpeningInventory
    {
        public static long Save(DateTime valueDate, string referenceNumber, string statementReference, string jsonDetails)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(jsonDetails))
                {
                    return 0;
                }

                int userId = AppUsers.GetCurrent().View.UserId.ToInt();
                int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
                long loginId = AppUsers.GetCurrent().View.LoginId.ToLong();

                Collection<OpeningStockType> details = GetStockDetails(jsonDetails);

                return Data.OneTimeSetup.OpeningInventory.Save(AppUsers.GetCurrentUserDB(), officeId, userId, loginId, valueDate, referenceNumber, statementReference, details);
            }
            catch (Exception ex)
            {
                Log.Warning("Could not save opening inventory entry. {Exception}", ex);
                throw;
            }
        }

        /// <summary>
        ///     <c>jsonDetails</c> is the <c>tableToJSON</c> payload: an array of row arrays of cell texts
        ///     (0 item code, 1 item name, 2 store, 3 quantity, 4 unit, 5 amount, ...).
        /// </summary>
        private static Collection<OpeningStockType> GetStockDetails(string json)
        {
            Collection<OpeningStockType> details = new Collection<OpeningStockType>();

            JToken result = Parse(json);

            if (result != null && result.Type != JTokenType.Null)
            {
                foreach (JToken item in result)
                {
                    OpeningStockType detail = new OpeningStockType();
                    detail.ItemCode = (string)item[0];
                    detail.StoreName = (string)item[2];
                    detail.Quantity = Conversion.TryCastInteger(GetValue(item[3]));
                    detail.UnitName = (string)item[4];
                    detail.Amount = Conversion.TryCastDecimal(GetValue(item[5]));

                    details.Add(detail);
                }
            }

            return details;
        }

        private static JToken Parse(string json)
        {
            using (StringReader stringReader = new StringReader(json))
            using (JsonTextReader reader = new JsonTextReader(stringReader))
            {
                //JavaScriptSerializer kept strings verbatim and parsed numbers as int/decimal.
                reader.DateParseHandling = DateParseHandling.None;
                reader.FloatParseHandling = FloatParseHandling.Decimal;
                return JToken.ReadFrom(reader);
            }
        }

        private static object GetValue(JToken token)
        {
            JValue value = token as JValue;
            return value != null ? value.Value : token;
        }
    }
}
