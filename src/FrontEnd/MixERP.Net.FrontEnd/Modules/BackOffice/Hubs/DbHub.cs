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


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.VisualBasic.FileIO;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Common.Models;
using MixERP.Net.Core.Modules.BackOffice.Services;
using MixERP.Net.i18n.Resources;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace MixERP.Net.Core.Modules.BackOffice.Hubs
{
    /// <summary>
    ///     SignalR 2 <c>DbHub</c> → ASP.NET Core SignalR hub, mapped by the host at <c>/signalr/dbHub</c>
    ///     (<c>app.MapHub&lt;DbHub&gt;("/signalr/dbHub")</c>; the <c>signalr-hubs.js</c> façade maps
    ///     <c>$.connection.dbHub.server.backupDatabase</c> → <c>BackupDatabase</c>).
    ///     <c>BackupDatabase(fileName)</c> validates the caller (signed in, admin, elevated), runs <c>pg_dump</c> through a
    ///     batch file, streams every output/error line to the caller (<c>getNotification</c>), then copies the resource
    ///     directory into the backup, zips it and reports <c>backupCompleted</c> / <c>backupFailed</c>. Client callback
    ///     names stay camelCase.
    /// </summary>
    /// <remarks>
    ///     Hub instances are transient: process output is raised on thread-pool threads, so every line is queued on a
    ///     <see cref="Channel{T}" /> and sent through the injected <see cref="IHubContext{THub}" /> to the calling connection
    ///     by a single awaited pump that is drained before the hub method returns (send order is preserved, no fire-and-forget,
    ///     no <c>Clients</c> use after the method returns).
    /// </remarks>
    [CLSCompliant(false)]
    [Authorize]
    public class DbHub : Hub
    {
        private readonly IHubContext<DbHub> hubContext;
        private string backupDirectory;
        private string batchFile;

        public DbHub(IHubContext<DbHub> hubContext)
        {
            this.hubContext = hubContext;
        }

        public async Task BackupDatabase(string fileName)
        {
            if (!await this.IsValidRequestAsync())
            {
                await this.Clients.Caller.SendAsync("getNotification", Warnings.AccessIsDenied, Warnings.AccessIsDenied);
                return;
            }

            if (string.IsNullOrWhiteSpace(fileName))
            {
                await this.Clients.Caller.SendAsync("backupFailed", Warnings.NoFileSpecified);
                return;
            }

            PostgreSQLServer server = new PostgreSQLServer
            {
                BinDirectory = ConfigurationHelper.GetDbServerParameter("PostgreSQLBinDirectory"),
                DatabaseBackupDirectory = ConfigurationHelper.GetDbServerParameter("DatabaseBackupDirectory"),
                //AppUsers.GetCurrentUserDB() read the catalog of the request user; a hub resolves it from the login id.
                DatabaseName = AppUsers.GetCurrent(this.GetGlobalLoginId()).Catalog,
                HostName = ConfigurationHelper.GetDbServerParameter("Server"),
                PortNumber = Conversion.TryCastInteger(ConfigurationHelper.GetDbServerParameter("Port")),
                UserId = ConfigurationHelper.GetDbServerParameter("UserId"),
                Password = ConfigurationHelper.GetDbServerParameter("Password")
            };

            server.Validate();

            if (server.IsValid && !string.IsNullOrWhiteSpace(server.BinDirectory) &&
                !string.IsNullOrWhiteSpace(server.DatabaseBackupDirectory))
            {
                await this.BackupAsync(server, fileName);
                return;
            }

            await this.Clients.Caller.SendAsync("backupFailed", Warnings.ConfigurationError);
        }

        private async Task BackupAsync(PostgreSQLServer server, string fileName)
        {
            string pgdumpPath = Path.Combine(server.BinDirectory, "pg_dump.exe");
            //HostingEnvironment.MapPath(virtual path) → content-root mapping.
            this.backupDirectory = VirtualPathMapper.MapPath(server.DatabaseBackupDirectory);

            if (this.backupDirectory != null)
            {
                this.backupDirectory = Path.Combine(this.backupDirectory, fileName);
                Directory.CreateDirectory(this.backupDirectory);

                string path = Path.Combine(this.backupDirectory, "db.backup");

                bool result = await this.BackupDatabaseAsync(pgdumpPath, server, path);

                if (result)
                {
                    StringBuilder message = new StringBuilder();
                    message.Append(Labels.DatabaseBackupSuccessful);
                    message.Append("&nbsp;");
                    message.Append("<a href='");
                    message.Append(
                        PageUtility.ResolveUrl(Path.Combine(server.DatabaseBackupDirectory, fileName + ".zip")));
                    message.Append("'");
                    message.Append(" target='_blank'>");
                    message.Append(Labels.ClickHereToDownload);
                    message.Append("</a>");

                    await this.Clients.Caller.SendAsync("backupCompleted", message.ToString());
                    return;
                }

                await this.Clients.Caller.SendAsync("backupFailed", Warnings.CannotCreateABackup);
            }
        }

        private void CompressBackupDirectory(bool removeSource)
        {
            ZipFile.CreateFromDirectory(this.backupDirectory, this.backupDirectory + ".zip");

            if (removeSource)
            {
                Directory.Delete(this.backupDirectory, true);
            }
        }

        private async Task<bool> BackupDatabaseAsync(string pgDumpPath, PostgreSQLServer server, string fileName)
        {
            this.CreateBatchFile(server, pgDumpPath, fileName);

            Channel<string> lines = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

            IClientProxy caller = this.hubContext.Clients.Client(this.Context.ConnectionId);
            Task pump = PumpNotificationsAsync(lines.Reader, caller);

            DataReceivedEventHandler dataReceived = (sender, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    lines.Writer.TryWrite(e.Data);
                }
            };

            try
            {
                using (Process process = new Process())
                {
                    process.StartInfo.FileName = this.batchFile;

                    process.StartInfo.CreateNoWindow = true;
                    process.StartInfo.ErrorDialog = false;
                    process.StartInfo.RedirectStandardInput = true;
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.RedirectStandardOutput = true;
                    process.StartInfo.RedirectStandardError = true;

                    process.ErrorDataReceived += dataReceived;
                    process.OutputDataReceived += dataReceived;

                    process.Start();

                    process.BeginErrorReadLine();
                    process.BeginOutputReadLine();

                    //Also waits for the redirected output/error streams to reach EOF.
                    await process.WaitForExitAsync();

                    process.ErrorDataReceived -= dataReceived;
                    process.OutputDataReceived -= dataReceived;
                }
            }
            finally
            {
                lines.Writer.TryComplete();
                await pump;
            }

            //The SignalR 2 hub ran this from the Process.Disposed event, i.e. right after the using block above and
            //before the success message.
            await this.CompletedAsync();

            return true;
        }

        private static async Task PumpNotificationsAsync(ChannelReader<string> reader, IClientProxy caller)
        {
            await foreach (string line in reader.ReadAllAsync())
            {
                try
                {
                    await caller.SendAsync("getNotification", line);
                }
                catch (Exception ex)
                {
                    Log.Warning("Could not send the database backup notification. {Exception}", ex);
                }
            }
        }

        private async Task CompletedAsync()
        {
            this.RemoveFile(this.batchFile);
            this.CopyResource();
            this.CompressBackupDirectory(true);
            await this.Clients.Caller.SendAsync("backupCompleted", string.Empty);
        }

        private void CopyResource()
        {
            string source = ConfigurationHelper.GetResourceDirectory();
            string destination = Path.Combine(this.backupDirectory, new DirectoryInfo(source).Name);

            FileSystem.CopyDirectory(source, destination);
        }

        private void CreateBatchFile(PostgreSQLServer server, string pgDumpPath, string fileName)
        {
            Collection<string> commands = new Collection<string>();
            commands.Add("@echo off");
            commands.Add("SET PGPASSWORD=" + server.Password);
            string command =
                @"""{0}"" --host ""{1}"" --port {2} --username ""{3}"" --format custom --blobs --verbose --file ""{4}"" ""{5}""";
            command = string.Format(CultureInfo.InvariantCulture, command, pgDumpPath, server.HostName,
                server.PortNumber, server.UserId, fileName, server.DatabaseName);
            commands.Add(command);
            commands.Add("exit");

            this.batchFile = fileName + ".bat";

            File.WriteAllText(this.batchFile, string.Join(Environment.NewLine, commands));
        }

        private void RemoveFile(string fileName)
        {
            try
            {
                if (File.Exists(fileName))
                {
                    File.Delete(fileName);
                }
            }
            catch
            {
                Log.Warning("Could not delete file: {FileName}.", fileName);
            }
        }

        private long GetGlobalLoginId()
        {
            if (this.Context == null || this.Context.User == null || this.Context.User.Identity == null)
            {
                return 0;
            }

            return Conversion.TryCastLong(this.Context.User.Identity.Name);
        }

        private async Task<bool> IsValidRequestAsync()
        {
            await Task.Delay(2000);

            if (this.Context == null)
            {
                await this.Clients.Caller.SendAsync("getNotification", Warnings.AccessIsDenied);
                return false;
            }

            long globalLoginId = this.GetGlobalLoginId();

            if (globalLoginId <= 0)
            {
                await this.Clients.Caller.SendAsync("getNotification", Warnings.AccessIsDenied);
                return false;
            }

            if (!AppUsers.GetCurrent(globalLoginId).View.IsAdmin.ToBool())
            {
                return false;
            }

            if (!AppUsers.GetCurrent(globalLoginId).View.Elevated.ToBool())
            {
                return false;
            }

            return true;
        }
    }
}
