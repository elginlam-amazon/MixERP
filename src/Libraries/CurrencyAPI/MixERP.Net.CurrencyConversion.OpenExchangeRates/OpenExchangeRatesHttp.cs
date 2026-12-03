using System;
using System.Net.Http;

namespace MixERP.Net.CurrencyConversion.OpenExchangeRates
{
    /// <summary>
    /// Supplies HttpClient instances for the Open Exchange Rates converter.
    /// The converter is discovered by reflection and created through its parameterless
    /// constructor, so constructor injection is not possible. The host may call
    /// <see cref="Configure"/> at startup with the application's IHttpClientFactory
    /// (register the named client <see cref="ClientName"/>). When not configured, a single
    /// shared, pooled HttpClient is used instead of creating one per request.
    /// </summary>
    public static class OpenExchangeRatesHttp
    {
        public const string ClientName = "OpenExchangeRates";

        private static IHttpClientFactory factory;

        private static readonly Lazy<HttpClient> SharedClient = new Lazy<HttpClient>(() =>
            new HttpClient(new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2)
            }));

        public static void Configure(IHttpClientFactory httpClientFactory)
        {
            factory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        }

        internal static HttpClient CreateClient()
        {
            IHttpClientFactory current = factory;
            return current != null ? current.CreateClient(ClientName) : SharedClient.Value;
        }
    }
}
