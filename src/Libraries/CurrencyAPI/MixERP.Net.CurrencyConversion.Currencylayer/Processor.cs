using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using MixERP.Net.Framework.Contracts.Currency;
using Newtonsoft.Json;

namespace MixERP.Net.CurrencyConversion.Currencylayer
{
    internal sealed class Processor
    {
        internal Processor(string apiUrl, string accessKeyName, string accessKey, string currenciesKey,
            List<string> currencies, string sourceKey, string source, string mediaType,
            bool removeSourceCurrencyFromResult, string userAgent, string resultSubKey, int decimalPlaces,
            string formatKey, string defaultFormat)
        {
            this.ApiUrl = apiUrl;
            this.AccessKeyName = accessKeyName;
            this.AccessKey = accessKey;
            this.CurrenciesKey = currenciesKey;
            this.Currencies = currencies;
            this.SourceKey = sourceKey;
            this.Source = source;
            this.MediaType = mediaType;
            this.RemoveSourceCurrencyFromResult = removeSourceCurrencyFromResult;
            this.UserAgent = userAgent;
            this.ResultSubKey = resultSubKey;
            this.DecimalPlaces = decimalPlaces;
            this.FormatKey = formatKey;
            this.DefaultFormat = defaultFormat;
        }

        internal string ApiUrl { get; private set; }
        internal string AccessKeyName { get; private set; }
        internal string AccessKey { get; private set; }
        internal string CurrenciesKey { get; private set; }
        internal List<string> Currencies { get; private set; }
        internal string SourceKey { get; private set; }
        internal string Source { get; private set; }
        internal string MediaType { get; private set; }
        internal bool RemoveSourceCurrencyFromResult { get; private set; }
        internal string UserAgent { get; private set; }
        internal string ResultSubKey { get; private set; }
        internal int DecimalPlaces { get; private set; }
        internal string FormatKey { get; private set; }
        internal string DefaultFormat { get; private set; }

        internal IEnumerable<CurrencyConversionResult> Process()
        {
            string url =
                new UrlHelper(this.ApiUrl, this.AccessKeyName, this.AccessKey, this.CurrenciesKey, this.Currencies,
                    this.SourceKey, this.Source, this.FormatKey, this.DefaultFormat).GetUrl();

            // Shared, pooled client (IHttpClientFactory when configured by the host); headers are
            // applied per request because the client instance is shared.
            HttpClient client = CurrencylayerHttp.GetClient();

            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Accept.Clear();
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(this.MediaType));
                request.Headers.Add("User-Agent", this.UserAgent);

                // ICurrencyConverter.GetResult() is a synchronous contract; use the native synchronous
                // HttpClient.Send API rather than blocking on an async Task.
                using (HttpResponseMessage response = client.Send(request))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string json;

                        using (StreamReader reader = new StreamReader(response.Content.ReadAsStream()))
                        {
                            json = reader.ReadToEnd();
                        }

                        dynamic content = JsonConvert.DeserializeObject<dynamic>(json);
                        Parser parser = new Parser(content, this.Source, this.RemoveSourceCurrencyFromResult,
                            this.ResultSubKey, this.DecimalPlaces);
                        return parser.Parse();
                    }
                }
            }

            return null;
        }
    }
}