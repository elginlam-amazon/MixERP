using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using MixERP.Net.Framework.Contracts.Currency;

namespace MixERP.Net.CurrencyConversion.OpenExchangeRates
{
    internal sealed class Processor
    {
        internal Processor(string apiUrl, string appIdKey, string appId, string currenciesKey, List<string> currencies,
            string baseCurrencyKey, string baseCurrency, bool specificCurrencies, string mediaType, string userAgent,
            string resultSubKey, int decimalPlaces)
        {
            this.ApiUrl = apiUrl;
            this.AppIdKey = appIdKey;
            this.AppId = appId;
            this.CurrenciesKey = currenciesKey;
            this.Currencies = currencies;
            this.BaseCurrencyKey = baseCurrencyKey;
            this.BaseCurrency = baseCurrency;
            this.SpecificCurrencies = specificCurrencies;
            this.MediaType = mediaType;
            this.UserAgent = userAgent;
            this.ResultSubKey = resultSubKey;
            this.DecimalPlaces = decimalPlaces;
        }

        internal string ApiUrl { get; private set; }
        internal string AppIdKey { get; private set; }
        internal string AppId { get; private set; }
        internal string CurrenciesKey { get; private set; }
        internal List<string> Currencies { get; private set; }
        internal string BaseCurrencyKey { get; private set; }
        internal string BaseCurrency { get; private set; }
        internal bool SpecificCurrencies { get; private set; }
        internal string MediaType { get; private set; }
        internal string UserAgent { get; private set; }
        internal string ResultSubKey { get; private set; }
        internal int DecimalPlaces { get; private set; }

        internal IEnumerable<CurrencyConversionResult> Process()
        {
            HttpClient client = OpenExchangeRatesHttp.CreateClient();

            using (HttpRequestMessage request = this.CreateRequest())
            using (HttpResponseMessage response = client.Send(request))
            using (Stream stream = response.Content.ReadAsStream())
            using (StreamReader reader = new StreamReader(stream))
            using (JsonTextReader jsonReader = new JsonTextReader(reader))
            {
                dynamic content = JsonSerializer.CreateDefault().Deserialize(jsonReader);
                return this.HandleResponse(response, content);
            }
        }

        internal async Task<IEnumerable<CurrencyConversionResult>> ProcessAsync(CancellationToken cancellationToken = default)
        {
            HttpClient client = OpenExchangeRatesHttp.CreateClient();

            using (HttpRequestMessage request = this.CreateRequest())
            using (HttpResponseMessage response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false))
            {
                dynamic content = await response.Content.ReadAsAsync<object>(cancellationToken).ConfigureAwait(false);
                return this.HandleResponse(response, content);
            }
        }

        private HttpRequestMessage CreateRequest()
        {
            string url =
                new UrlHelper(this.ApiUrl, this.AppIdKey, this.AppId, this.CurrenciesKey, this.Currencies,
                    this.BaseCurrencyKey, this.BaseCurrency, this.SpecificCurrencies).GetUrl();

            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Clear();
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(this.MediaType));
            request.Headers.TryAddWithoutValidation("User-Agent", this.UserAgent);
            return request;
        }

        private IEnumerable<CurrencyConversionResult> HandleResponse(HttpResponseMessage response, dynamic content)
        {
            if (response.IsSuccessStatusCode)
            {
                Parser parser = new Parser(content, this.ResultSubKey, this.DecimalPlaces);
                return parser.Parse();
            }


            string statusCode = content["status"].ToString();
            string reasonPhrase = content["message"].ToString();
            string desscription = content["description"].ToString();

            throw new OpenExchangeRatesException(statusCode + " (" + reasonPhrase + ") - " + desscription);
        }
    }
}