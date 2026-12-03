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
using MixERP.Net.Core.Modules.Finance.Data.Helpers;
using MixERP.Net.Entities.Core;
using MixERP.Net.Entities.Models.Transactions;
using MixERP.Net.WebControls.StockTransactionFactory.Helpers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace MixERP.Net.Core.Modules.Finance.Services.Entry
{
    /// <summary>
    ///     Former ASMX script service <c>/Modules/Finance/Services/Entry/JournalVoucher.asmx</c> (used by
    ///     <c>scripts/entry/JournalVoucher.js</c>). Mapped by <see cref="FinanceServiceEndpoints.MapFinanceServices" />.
    /// </summary>
    public static class JournalVoucher
    {
        public static long Save(DateTime valueDate, DateTime bookDate, string referenceNumber, string data, int costCenterId, string attachmentsJSON)
        {
            try
            {
                Collection<JournalDetail> details = GetJournalDetailCollection(data);

                Collection<Attachment> attachments = CollectionHelper.GetAttachmentCollection(attachmentsJSON);

                foreach (JournalDetail model in details)
                {
                    if (model.Debit > 0 && model.Credit > 0)
                    {
                        throw new InvalidOperationException("Invalid data");
                    }

                    if (model.Debit == 0 && model.Credit == 0)
                    {
                        throw new InvalidOperationException("Invalid data");
                    }

                    if (model.Credit < 0 || model.Debit < 0)
                    {
                        throw new InvalidOperationException("Invalid data");
                    }

                    if (!AccountHelper.AccountNumberExists(AppUsers.GetCurrentUserDB(), model.AccountNumber))
                    {
                        throw new InvalidOperationException("Invalid account " + model.AccountNumber);
                    }

                    if (model.Credit > 0)
                    {
                        if (AccountHelper.IsCashAccount(AppUsers.GetCurrentUserDB(), model.AccountNumber))
                        {
                            if (
                                !CashRepositories.CashRepositoryCodeExists(AppUsers.GetCurrentUserDB(),
                                    model.CashRepositoryCode))
                            {
                                throw new InvalidOperationException("Invalid cash repository " +
                                                                    model.CashRepositoryCode);
                            }

                            if (
                                CashRepositories.GetBalance(AppUsers.GetCurrentUserDB(), model.CashRepositoryCode,
                                    model.CurrencyCode) < model.Credit)
                            {
                                throw new InvalidOperationException("Insufficient balance in cash repository.");
                            }
                        }
                    }
                }

                decimal drTotal = (from detail in details select detail.LocalCurrencyDebit).Sum();
                decimal crTotal = (from detail in details select detail.LocalCurrencyCredit).Sum();

                if (drTotal != crTotal)
                {
                    throw new InvalidOperationException("Referencing sides are not equal.");
                }

                int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
                int userId = AppUsers.GetCurrent().View.UserId.ToInt();
                long loginId = AppUsers.GetCurrent().View.LoginId.ToLong();

                return Transaction.Add(AppUsers.GetCurrentUserDB(), valueDate, bookDate, officeId, userId, loginId, costCenterId,
                    referenceNumber, details, attachments);
            }
            catch (Exception ex)
            {
                Log.Warning("Could not save transaction. {Exception}", ex);
                throw;
            }
        }

        /// <summary>
        ///     <c>data</c> is the JSON array of grid rows built by JournalVoucher.js
        ///     (<c>[[statementReference, accountNumber, account, cashRepositoryCode, currencyCode, debit, credit, er,
        ///     lcDebit, lcCredit], ...]</c>). Formerly <c>JavaScriptSerializer.Deserialize&lt;dynamic&gt;</c>; now a
        ///     Newtonsoft <see cref="JArray" /> read with the same semantics: strings kept verbatim (no date parsing),
        ///     non-integer numbers as <see cref="decimal" /> (JavaScriptSerializer produced decimal), and the numeric
        ///     columns converted with <see cref="Conversion.TryCastDecimal(object)" /> as before.
        /// </summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity")]
        private static Collection<JournalDetail> GetJournalDetailCollection(string json)
        {
            Collection<JournalDetail> details = new Collection<JournalDetail>();

            JArray result = ParseArray(json);

            foreach (JToken item in result)
            {
                JournalDetail detail = new JournalDetail();
                detail.StatementReference = GetString(item[0]);
                detail.AccountNumber = GetString(item[1]);
                detail.Account = GetString(item[2]);
                detail.CashRepositoryCode = GetString(item[3]);
                detail.CurrencyCode = GetString(item[4]);
                detail.Debit = Conversion.TryCastDecimal(GetValue(item[5]));
                detail.Credit = Conversion.TryCastDecimal(GetValue(item[6]));
                detail.ExchangeRate = Conversion.TryCastDecimal(GetValue(item[7]));
                detail.LocalCurrencyDebit = Conversion.TryCastDecimal(GetValue(item[8]));
                detail.LocalCurrencyCredit = Conversion.TryCastDecimal(GetValue(item[9]));
                details.Add(detail);
            }

            return details;
        }

        private static JArray ParseArray(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                //JavaScriptSerializer returned null for an empty input and the foreach over it failed;
                //an empty detail collection makes Transaction.Add fail with Errors.NoTransactionToPost instead.
                return new JArray();
            }

            using (StringReader textReader = new StringReader(json))
            using (JsonTextReader reader = new JsonTextReader(textReader))
            {
                reader.DateParseHandling = DateParseHandling.None;
                reader.FloatParseHandling = FloatParseHandling.Decimal;

                JToken token = JToken.ReadFrom(reader);
                JArray array = token as JArray;

                if (array == null)
                {
                    throw new InvalidOperationException("Invalid data");
                }

                return array;
            }
        }

        private static object GetValue(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
            {
                return null;
            }

            JValue value = token as JValue;
            return value != null ? value.Value : token.ToString(Formatting.None);
        }

        private static string GetString(JToken token)
        {
            object value = GetValue(token);

            if (value == null)
            {
                return null;
            }

            string text = value as string;
            return text ?? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
