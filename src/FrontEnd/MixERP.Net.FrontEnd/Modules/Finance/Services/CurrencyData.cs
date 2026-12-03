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
using MixERP.Net.Core.Modules.Finance.Data.Core;
using MixERP.Net.Core.Modules.Finance.Data.Helpers;
using MixERP.Net.Core.Modules.Finance.Services.Models;
using MixERP.Net.Entities.Core;
using MixERP.Net.Framework.Contracts.Currency;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace MixERP.Net.Core.Modules.Finance.Services
{
    /// <summary>
    ///     Former ASMX script service <c>/Modules/Finance/Services/CurrencyData.asmx</c> (used by
    ///     <c>scripts/UpdateExchangeRates.js</c>). Mapped by <see cref="FinanceServiceEndpoints.MapFinanceServices" />.
    /// </summary>
    public static class CurrencyData
    {
        public static IEnumerable<Currency> GetExchangeCurrencies()
        {
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            return Currencies.GetExchangeCurrencies(AppUsers.GetCurrentUserDB(), officeId);
        }

        public static IEnumerable<CurrencyConversionResult> GetExchangeRates(string moduleName)
        {
            if (string.IsNullOrWhiteSpace(moduleName))
            {
                return null;
            }

            //moduleName is the assembly-qualified name returned by GetModules (CurrencyConverter.AssemblyQualifiedName);
            //the host force-loads the CurrencyConversion.* assemblies so the type resolves.
            Type type = Type.GetType(moduleName);

            if (type == null)
            {
                return null;
            }

            object instance = Activator.CreateInstance(type);
            ICurrencyConverter converter = (ICurrencyConverter) instance;

            if (converter == null)
            {
                return null;
            }

            IEnumerable<string> currencies = GetExchangeCurrencies().Select(c => c.CurrencyCode);

            converter.BaseCurrency = AppUsers.GetCurrent().View.CurrencyCode;
            converter.CurrencyCodes = currencies.ToList();
            return converter.GetResult();
        }

        public static Collection<ListItem> GetModules()
        {
            Collection<ListItem> items = new Collection<ListItem>();

            foreach (CurrencyConverter module in CurrencyConverter.GetEnabled())
            {
                items.Add(new ListItem(module.Name, module.AssemblyQualifiedName));
            }

            return items;
        }

        public static bool SaveExchangeRates(List<Data.Models.ExchangeRate> exchangeRates)
        {
            if (exchangeRates == null || exchangeRates.Count().Equals(0))
            {
                return false;
            }

            string catalog = AppUsers.GetCurrentUserDB();
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            string baseCurrency = AppUsers.GetCurrent().View.CurrencyCode;


            ExchangeRates.SaveExchangeRates(catalog, officeId, baseCurrency, exchangeRates);
            return true;
        }
    }
}
