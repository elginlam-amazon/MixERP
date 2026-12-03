using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MixERP.Net.Framework.Contracts.Currency;
using MixERP.Net.Common.Helpers;
using MixERP.Net.ApplicationState.Cache;

namespace MixERP.Net.CurrencyConversion.OpenExchangeRates
{
    public sealed class Converter : ICurrencyConverter
    {
        public string ConverterName
        {
            get { return "Open Exchange Rates"; }
        }

        public string BaseCurrency { get; set; }
        public List<string> CurrencyCodes { get; set; }

        public bool Enabled
        {
            get
            {
                return
                    DbConfig.GetOpenExchangeRatesParameter(AppUsers.GetCurrentUserDB(), "Enabled")
                        .ToUpperInvariant()
                        .Equals("TRUE");
            }
        }

        public string ConfigFileName
        {
            get { return Config.ConfigFileName; }
        }

        public IEnumerable<CurrencyConversionResult> GetResult()
        {
            return this.CreateProcessor().Process();
        }

        public Task<IEnumerable<CurrencyConversionResult>> GetResultAsync(CancellationToken cancellationToken = default)
        {
            return this.CreateProcessor().ProcessAsync(cancellationToken);
        }

        private Processor CreateProcessor()
        {
            return new Processor(Config.ApiUrl, Config.AppIdKey, Config.AppId, Config.CurrenciesKey,
                this.CurrencyCodes, Config.BaseCurrencyKey, this.BaseCurrency, Config.SpecificCurrencies,
                Config.MediaType, Config.UserAgent, Config.ResultSubKey, Config.DecimalPlaces);
        }
    }
}