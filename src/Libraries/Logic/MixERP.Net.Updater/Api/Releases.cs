using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace MixERP.Net.Updater.Api
{
    public static class Releases
    {
        private static readonly HttpClient Client = new HttpClient();

        public static async Task<IEnumerable<Release>> GetReleases()
        {
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, Config.ApiUrl))
                {
                    request.Headers.Accept.Clear();
                    request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(Config.MediaType));
                    request.Headers.TryAddWithoutValidation("User-Agent", Config.UserAgent);

                    using (HttpResponseMessage response = await Client.SendAsync(request))
                    {
                        if (response.IsSuccessStatusCode)
                        {
                            dynamic content = await response.Content.ReadAsAsync<dynamic>();

                            List<Release> releases = new List<Release>();

                            foreach (dynamic release in content)
                            {
                                releases.Add(Release.Parse(release, Config.AssetsKey));
                            }


                            return releases;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            return null;
        }
    }
}