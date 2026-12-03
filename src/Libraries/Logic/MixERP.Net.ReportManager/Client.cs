using Serilog;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;


namespace MixERP.Net.ReportManager
{
    internal class Client
    {
        // A single shared HttpClient avoids socket exhaustion. This library has no DI
        // composition root, so IHttpClientFactory cannot be injected here.
        private static readonly HttpClient SharedClient = new HttpClient();

        internal Client(string url)
        {
            this.Url = url;
        }

        internal string Url { get; set; }

        internal async Task<IEnumerable<Report>> FetchReports()
        {
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, this.Url))
                {
                    request.Headers.Accept.Clear();
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(Config.MediaType));
                    request.Headers.TryAddWithoutValidation("User-Agent", Config.UserAgent);

                    using (HttpResponseMessage response = await SharedClient.SendAsync(request))
                    {
                        if (response.IsSuccessStatusCode)
                        {
                            dynamic content = await response.Content.ReadAsAsync<dynamic>();

                            Parser parser = new Parser(content);
                            IEnumerable<Report> reports = parser.Parse();

                            return reports;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
                //Swallow
            }

            return null;
        }

        internal async Task<string> GetContentAsync()
        {
            using (HttpResponseMessage response = await SharedClient.GetAsync(this.Url))
            {
                response.EnsureSuccessStatusCode();
                string content = await response.Content.ReadAsStringAsync();
                Console.WriteLine("{0}", content);
                return content;
            }
        }
    }
}
