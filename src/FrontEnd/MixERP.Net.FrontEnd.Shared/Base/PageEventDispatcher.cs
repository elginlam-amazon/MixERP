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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     The event-dispatch behaviour of <see cref="ComponentBase" />'s <c>IHandleEvent.HandleEventAsync</c>, used by the
    ///     MixERP bases that re-implement <see cref="IHandleEvent" /> to run the postback checks first.
    /// </summary>
    internal static class PageEventDispatcher
    {
        /// <summary>
        ///     Invokes the callback, re-renders after its synchronous part and, when the handler is still running,
        ///     re-renders again once it completed (a cancelled handler does not re-render; a faulted one rethrows).
        /// </summary>
        internal static async Task InvokeAsync(EventCallbackWorkItem callback, object arg, Action stateHasChanged)
        {
            Task task = callback.InvokeAsync(arg);
            bool shouldAwaitTask = task.Status != TaskStatus.RanToCompletion && task.Status != TaskStatus.Canceled;

            stateHasChanged();

            if (!shouldAwaitTask)
            {
                return;
            }

            try
            {
                await task.ConfigureAwait(true);
            }
            catch
            {
                if (task.IsCanceled)
                {
                    return;
                }

                throw;
            }

            stateHasChanged();
        }
    }
}
