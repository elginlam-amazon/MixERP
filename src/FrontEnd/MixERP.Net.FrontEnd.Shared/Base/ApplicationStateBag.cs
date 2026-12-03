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
using System.Collections.Concurrent;
using System.Threading;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Application-wide state bag that replaces the WebForms <c>HttpApplicationState</c> (<c>Application[...]</c>).
    ///     Register it as a singleton in the host and assign <see cref="Current" /> once at startup
    ///     (<c>ApplicationStateBag.Current = app.Services.GetRequiredService&lt;ApplicationStateBag&gt;()</c>).
    /// </summary>
    public sealed class ApplicationStateBag
    {
        private static ApplicationStateBag current;
        private readonly ConcurrentDictionary<string, object> items = new ConcurrentDictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        private int updateAvailable;

        /// <summary>
        ///     The application-wide instance (set by the host at startup). Never null: a default
        ///     instance is created on first access when the host has not assigned one.
        /// </summary>
        public static ApplicationStateBag Current
        {
            get
            {
                if (Volatile.Read(ref current) == null)
                {
                    Interlocked.CompareExchange(ref current, new ApplicationStateBag(), null);
                }

                return Volatile.Read(ref current);
            }
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                Volatile.Write(ref current, value);
            }
        }

        /// <summary>
        ///     Replaces <c>Application["UpdateAvailable"]</c>, set by the update check at startup
        ///     (UpdateManager.CheckForUpdates) and read by <see cref="MixERPMasterPage" />.
        /// </summary>
        public bool UpdateAvailable
        {
            get { return Volatile.Read(ref this.updateAvailable) == 1; }
            set { Volatile.Write(ref this.updateAvailable, value ? 1 : 0); }
        }

        /// <summary>
        ///     Generic <c>Application[key]</c> access (case-insensitive keys, as HttpApplicationState).
        ///     Reading an absent key returns null; assigning null removes the key.
        /// </summary>
        public object this[string key]
        {
            get
            {
                object value;
                return key != null && this.items.TryGetValue(key, out value) ? value : null;
            }
            set
            {
                if (key == null)
                {
                    throw new ArgumentNullException(nameof(key));
                }

                if (value == null)
                {
                    object removed;
                    this.items.TryRemove(key, out removed);
                    return;
                }

                this.items[key] = value;
            }
        }
    }
}
