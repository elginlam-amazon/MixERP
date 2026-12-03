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

using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using MixERP.Net.Updater;
using MixERP.Net.Updater.Api;
using MixERP.Net.Updater.Installation;
using Serilog;

namespace MixERP.Net.FrontEnd.Hubs
{
    /// <summary>
    ///     SignalR 2 <c>UpdateHub</c> → ASP.NET Core SignalR hub, mapped at <c>/signalr/updateHub</c>.
    ///     <c>InstallUpdates()</c> validates the caller (signed-in, admin, elevated), finds the latest release asset
    ///     matching <c>Config.UpdateKeyword</c> and runs the <see cref="UpdateInstaller" />, broadcasting
    ///     <c>updateInstallationNotification(timestamp, description, message)</c> for every progress step.
    ///     Hub instances are transient, so the progress callback (raised while the installer runs) broadcasts through
    ///     the injected <see cref="IHubContext{THub}" />.
    /// </summary>
    [CLSCompliant(false)]
    [Authorize]
    public class UpdateHub : Hub
    {
        private readonly IHubContext<UpdateHub> hubContext;

        public UpdateHub(IHubContext<UpdateHub> hubContext)
        {
            this.hubContext = hubContext;
        }

        public async Task InstallUpdates()
        {
            if (!await this.IsValidRequestAsync())
            {
                await this.NotifyAsync("Cannot Update", Warnings.AccessIsDenied);
                return;
            }

            string catalog = AppUsers.GetCurrent(this.GetGlobalLoginId()).Catalog;
            string downloadUrl = string.Empty;
            string[] toBackup =
            {
                DbConfig.GetAttachmentParameter(catalog, "AttachmentsDirectory"),
                ConfigurationHelper.GetDbServerParameter("DatabaseBackupDirectory")
            };

            Release release;

            try
            {
                UpdateManager updater = new UpdateManager();
                release = await updater.GetLatestRelease();
            }
            catch
            {
                await this.NotifyAsync("Cannot Update", "Cannot start the update because no release was found.");
                return;
            }

            if (release == null)
            {
                // The SignalR 2 hub kept an empty Release instance here and failed on its null asset list.
                await this.NotifyAsync("Cannot Update", "Cannot start the update because no release was found.");
                return;
            }

            string keyword = Config.UpdateKeyword;

            Asset ass = release.Assets == null
                ? null
                : release.Assets.FirstOrDefault(a => a.Name.ToUpperInvariant().Contains(keyword.ToUpperInvariant()));

            if (ass != null)
            {
                downloadUrl = ass.DownloadUrl;
            }

            if (string.IsNullOrWhiteSpace(downloadUrl))
            {
                await this.NotifyAsync("Cannot Update", "Cannot start the update because no download was found on the release.");
                return;
            }

            await this.InstallUpdateAsync(downloadUrl, toBackup);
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

        private async Task InstallUpdateAsync(string downloadUrl, string[] toBackup)
        {
            UpdateInstaller installer = new UpdateInstaller(downloadUrl, toBackup);
            installer.Progress += this.Installer_Progress;

            await this.NotifyAsync("Update Started", "The update process has started.");

            try
            {
                // UpdateInstaller.Update() is synchronous (download, backup, extract, patch); keep it off the hub
                // dispatch loop. The request/user context flows into the task.
                await Task.Run(() => installer.Update());
            }
            catch (Exception ex)
            {
                Log.Error("Exception occurred. {Exception}.", ex);
                await this.NotifyAsync(Titles.UnknownError, ex.Message);
            }
            finally
            {
                installer.Progress -= this.Installer_Progress;
            }
        }

        private Task NotifyAsync(string description, string message)
        {
            return this.Clients.All.SendAsync("updateInstallationNotification", DateTime.UtcNow, description, message);
        }

        private void Installer_Progress(ProgressInfo progressInfo)
        {
            Task send = this.hubContext.Clients.All.SendAsync("updateInstallationNotification", progressInfo.Timestamp,
                progressInfo.Description, progressInfo.Message);

            send.ContinueWith(t => Log.Warning("Could not broadcast the update progress. {Exception}.", t.Exception),
                TaskContinuationOptions.OnlyOnFaulted);
        }
    }
}
