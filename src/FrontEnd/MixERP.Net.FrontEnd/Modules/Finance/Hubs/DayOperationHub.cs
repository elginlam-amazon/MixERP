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
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Events;
using MixERP.Net.Common.Extensions;
using MixERP.Net.i18n.Resources;
using Serilog;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MixERP.Net.Core.Modules.Finance.Hubs
{
    /// <summary>
    ///     SignalR 2 <c>DayOperationHub</c> → ASP.NET Core SignalR hub. The host maps it with
    ///     <c>app.MapHub&lt;DayOperationHub&gt;(FinanceServiceEndpoints.DayOperationHubPath)</c>
    ///     (<c>/signalr/dayOperationHub</c>, the URL the <c>signalr-hubs.js</c> façade uses for
    ///     <c>$.connection.dayOperationHub</c>).
    ///     <list type="bullet">
    ///         <item>
    ///             Server method <c>PerformEOD</c> (the page script calls <c>server.performEOD()</c>; the façade invokes
    ///             the PascalCase name).
    ///         </item>
    ///         <item>
    ///             Client callback <c>getNotification(message[, condition])</c>, raised for every PostgreSQL notice the
    ///             EOD function emits. The notices are raised synchronously by <see cref="Data.EODOperation.Perform" />,
    ///             so they are sent through the injected <see cref="IHubContext{THub}" /> to the calling connection
    ///             (hub instances are transient) and all sends are awaited before the invocation completes.
    ///         </item>
    ///     </list>
    /// </summary>
    [CLSCompliant(false)]
    [Authorize]
    public class DayOperationHub : Hub
    {
        private readonly IHubContext<DayOperationHub> hubContext;

        public DayOperationHub(IHubContext<DayOperationHub> hubContext)
        {
            this.hubContext = hubContext;
        }

        public async Task PerformEOD()
        {
            if (!await this.IsValidRequestAsync())
            {
                await this.Clients.Caller.SendAsync("getNotification", Warnings.AccessIsDenied, Warnings.AccessIsDenied);
                return;
            }

            long globalLoginId = this.GetGlobalLoginId();

            //SignalR 2 read AppUsers.GetCurrentUserDB() / AppUsers.GetCurrent() (the legacy request context of the hub
            //request); the request context is not reliable inside an ASP.NET Core hub invocation, so the same
            //cached login is resolved from the authenticated global login id (as UpdateHub does).
            MetaLogin login = AppUsers.GetCurrent(globalLoginId);
            string catalog = login.Catalog;
            long loginId = login.View.LoginId.ToLong();

            string connectionId = this.Context.ConnectionId;
            List<Task> sends = new List<Task>();
            object sync = new object();

            Data.EODOperation operation = new Data.EODOperation();

            EventHandler<MixERPPGEventArgs> handler = (sender, e) =>
            {
                Task send = this.hubContext.Clients.Client(connectionId)
                    .SendAsync("getNotification", e.AdditionalInformation, e.Condition);

                lock (sync)
                {
                    sends.Add(send);
                }
            };

            operation.NotificationReceived += handler;

            try
            {
                //Perform() is a synchronous, long-running database call (CommandTimeout 3600) that raises the
                //notices on its own thread; keep it off the hub dispatch loop.
                await Task.Run(() => operation.Perform(catalog, loginId));
            }
            finally
            {
                operation.NotificationReceived -= handler;
                await this.AwaitSendsAsync(sends, sync);
            }
        }

        private async Task AwaitSendsAsync(List<Task> sends, object sync)
        {
            Task[] pending;

            lock (sync)
            {
                pending = sends.ToArray();
            }

            try
            {
                await Task.WhenAll(pending);
            }
            catch (Exception ex)
            {
                Log.Warning("Could not send the EOD notification to connection {ConnectionId}. {Exception}",
                    this.Context.ConnectionId, ex);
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
