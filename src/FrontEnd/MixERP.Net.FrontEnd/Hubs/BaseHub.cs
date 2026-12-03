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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using MixERP.Net.ApplicationState.Cache;

namespace MixERP.Net.FrontEnd.Hubs
{
    /// <summary>
    ///     SignalR 2 <c>BaseHub</c> → ASP.NET Core SignalR hub, mapped at <c>/signalr/baseHub</c>.
    ///     <c>Terminate(counter)</c> broadcasts <c>terminate(counter, catalog)</c> to every client (the masters show the
    ///     EOD "save your work" countdown for the matching catalog).
    /// </summary>
    [CLSCompliant(false)]
    [Authorize]
    public class BaseHub : Hub
    {
        public Task Terminate(int counter)
        {
            string catalog = this.GetCurrentUserDB();
            return this.Clients.All.SendAsync("terminate", counter, catalog);
        }

        /// <summary>
        ///     <c>AppUsers.GetCurrentUserDB()</c> for the hub caller: the catalog of the signed-in global login
        ///     (cookie principal Name = global login id), read from the hub connection's user.
        /// </summary>
        private string GetCurrentUserDB()
        {
            long globalLoginId = 0;

            if (this.Context.User != null && this.Context.User.Identity != null)
            {
                long.TryParse(this.Context.User.Identity.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out globalLoginId);
            }

            return AppUsers.GetCurrent(globalLoginId).Catalog;
        }
    }
}
