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
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using MixERP.Net.FrontEnd.Base;
using Serilog;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     Replaces <c>UpdateManager.CheckForUpdates(this.Application)</c> in Global.asax Application_Start (it was an
    ///     <c>async void</c> fire-and-forget call). Runs the same check once after the host started and sets the
    ///     singleton <see cref="ApplicationStateBag.UpdateAvailable" /> (formerly <c>Application["UpdateAvailable"]</c>).
    ///     Any failure is logged; it never stops the host.
    /// </summary>
    internal sealed class UpdateCheckHostedService : BackgroundService
    {
        private readonly ApplicationStateBag application;

        public UpdateCheckHostedService(ApplicationStateBag application)
        {
            this.application = application;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Yield();
                await UpdateManager.CheckForUpdatesAsync(this.application);
            }
            catch (Exception ex)
            {
                Log.Error("Exception occurred. {Exception}.", ex);
            }
        }
    }
}
