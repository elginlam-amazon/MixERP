using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MixERP.Net.Common;
using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.Updater.Installation.Tasks
{
    internal class DownloadUpdate : UpdateTask
    {
        // Matches the legacy WebClient read size so progress is reported at the same rate.
        private const int BufferSize = 65536;

        // Legacy WebClient applied a 300-second read/write timeout; reproduced here as an idle timeout per read.
        private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(300);
        private static readonly HttpClient Client = new HttpClient();

        public DownloadUpdate(UpdaterConfig config)
            : base(config)
        {
        }

        public override string Description
        {
            get { return Titles.DownloadingUpdate; }
        }

        public override void Run()
        {
            string temp = PageUtility.MapPath(this.Config.TempPath);
            string downloadFrom = this.Config.DownloadUrl;
            this.Download(temp, downloadFrom, this.Config.GetDownloadDestination());
        }

        private void Download(string temp, string downloadFrom, string destination)
        {
            if (!Directory.Exists(temp))
            {
                Directory.CreateDirectory(temp);
            }

            string message = string.Format(CultureInfo.DefaultThreadCurrentCulture, Labels.DownloadingUpdateFrom, downloadFrom);

            this.OnProgress(new ProgressInfo(this.Description, message));

            Task task = Task.Run(async () => { await this.DownloadTask(downloadFrom, destination); });
            task.Wait();
        }

        private async Task DownloadTask(string downloadFrom, string destination)
        {
            try
            {
                using (HttpResponseMessage response = await Client.GetAsync(new Uri(downloadFrom), HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();

                    long? totalBytes = response.Content.Headers.ContentLength;

                    using (Stream source = await response.Content.ReadAsStreamAsync())
                    using (FileStream target = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, true))
                    {
                        byte[] buffer = new byte[BufferSize];
                        long received = 0;
                        int read;

                        using (CancellationTokenSource idle = new CancellationTokenSource(IdleTimeout))
                        {
                            while ((read = await source.ReadAsync(buffer, 0, buffer.Length, idle.Token)) > 0)
                            {
                                idle.CancelAfter(IdleTimeout);
                                await target.WriteAsync(buffer, 0, read);
                                received += read;

                                int percent = totalBytes.HasValue && totalBytes.Value > 0 ? (int)(received * 100 / totalBytes.Value) : 0;
                                this.OnDownloadProgress(percent);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // WebClient removed the partially downloaded file on failure.
                try
                {
                    if (File.Exists(destination))
                    {
                        File.Delete(destination);
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }

                this.OnDownloadComplete(ex);
                throw;
            }

            this.OnDownloadComplete(null);
        }

        private void OnDownloadComplete(Exception error)
        {
            string message = Labels.DownloadSuccessful;

            if (error != null)
            {
                message = error.Message;
            }

            this.OnProgress(new ProgressInfo(this.Description, message));
        }

        private void OnDownloadProgress(int progressPercentage)
        {
            string message = string.Format(CultureInfo.DefaultThreadCurrentCulture, Labels.PercentCompleted, progressPercentage);

            this.OnProgress(new ProgressInfo(this.Description, message));
        }
    }
}