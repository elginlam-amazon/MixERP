using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace MixERP.Net.ReportManager
{
    public class Repository
    {
        /// <summary>
        /// Fire-and-forget entry point kept for legacy callers.
        /// Hosts should prefer awaiting <see cref="DownloadAndInstallReportsAsync"/> from an
        /// IHostedService/BackgroundService.
        /// </summary>
        public static async void DownloadAndInstallReports()
        {
            await DownloadAndInstallReportsAsync();
        }

        public static async Task DownloadAndInstallReportsAsync()
        {
            Client client = new Client(Config.ApiUrl);
            IEnumerable<Report> reports = await client.FetchReports();
            Collection<ReportMenu> menus = new Collection<ReportMenu>();

            if (reports == null)
            {
                return;
            }

            foreach (Report report in reports)
            {
                client.Url = report.DownloadUrl;
                string content = await client.GetContentAsync();

                MenuParser parser = new MenuParser(content, report.FileName);
                menus.Add(parser.Parse());

                Serializer serializer = new Serializer(report.FileName, content);
                serializer.Serialize();
            }

            DataLayer.AddMenus(menus);
        }
    }
}
