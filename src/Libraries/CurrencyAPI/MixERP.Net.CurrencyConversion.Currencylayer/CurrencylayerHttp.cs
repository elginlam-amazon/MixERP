using System;
using System.Net.Http;
using System.Threading;

namespace MixERP.Net.CurrencyConversion.Currencylayer
{
    /// <summary>
    /// Supplies the HttpClient used to call the Currencylayer API.
    /// <see cref="Converter"/> is instantiated via reflection (Activator.CreateInstance) by
    /// MixERP.Net.Framework's CurrencyConverter.GetAll(), so constructor injection is not possible.
    /// The host may call <see cref="Configure"/> at startup with the DI-provided IHttpClientFactory
    /// (after registering services.AddHttpClient(CurrencylayerHttp.ClientName)). Until then a single,
    /// process-wide pooled HttpClient is used.
    /// </summary>
    public static class CurrencylayerHttp
    {
        public const string ClientName = "Currencylayer";

        private static IHttpClientFactory factory;

        private static readonly Lazy<HttpClient> FallbackClient = new Lazy<HttpClient>(
            () => new HttpClient(new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            }),
            LazyThreadSafetyMode.ExecutionAndPublication);

        public static void Configure(IHttpClientFactory httpClientFactory)
        {
            if (httpClientFactory == null)
            {
                throw new ArgumentNullException(nameof(httpClientFactory));
            }

            factory = httpClientFactory;
        }

        internal static HttpClient GetClient()
        {
            IHttpClientFactory configured = factory;

            if (configured != null)
            {
                return configured.CreateClient(ClientName);
            }

            return FallbackClient.Value;
        }
    }
}
