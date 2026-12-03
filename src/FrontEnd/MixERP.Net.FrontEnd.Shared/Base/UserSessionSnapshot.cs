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
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Newtonsoft.Json;
using Serilog;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Scoped snapshot of the session values that components need while they run inside a Blazor circuit,
    ///     where no <see cref="ISession" /> is reachable (HttpContext is null or synthetic in a circuit).
    ///     <para>
    ///         Capture it from a real request: during static SSR / prerendering (the master page base does this with
    ///         its cascading HttpContext), and in the host's circuit handler from the <c>/_blazor</c> connection
    ///         request (which carries the session cookie when <c>UseSession()</c> runs before the Blazor endpoints).
    ///     </para>
    ///     Register as <c>builder.Services.AddScoped&lt;UserSessionSnapshot&gt;()</c>.
    /// </summary>
    public sealed class UserSessionSnapshot
    {
        /// <summary>
        ///     Session key written by Services/User.asmx (Authenticate) after a successful sign-in.
        /// </summary>
        public const string FirstStepsPendingKey = "FirstStepsPending";

        private static readonly string[] DefaultKeys = { FirstStepsPendingKey };

        private readonly Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);
        private readonly object syncRoot = new object();

        /// <summary>
        ///     True once a session has been read into this snapshot.
        /// </summary>
        public bool IsCaptured { get; private set; }

        /// <summary>
        ///     The captured <c>Session["FirstStepsPending"]</c> value (a boolean, or null when it was never set).
        /// </summary>
        public object FirstStepsPending
        {
            get { return this.Get(FirstStepsPendingKey); }
        }

        /// <summary>
        ///     Returns the captured session value, or null.
        /// </summary>
        public object Get(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            lock (this.syncRoot)
            {
                object value;
                return this.values.TryGetValue(key, out value) ? value : null;
            }
        }

        /// <summary>
        ///     Overrides a captured value (e.g. after the component itself changed the session in SSR).
        /// </summary>
        public void Set(string key, object value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            lock (this.syncRoot)
            {
                this.values[key] = value;
            }
        }

        /// <summary>
        ///     Reads the snapshot keys from the session of a real request. Returns false (and keeps any previous
        ///     snapshot) when the context has no available session.
        /// </summary>
        [CLSCompliant(false)]
        public bool Capture(HttpContext context)
        {
            return this.Capture(context, DefaultKeys);
        }

        /// <summary>
        ///     Reads the given keys from the session of a real request.
        /// </summary>
        [CLSCompliant(false)]
        public bool Capture(HttpContext context, IEnumerable<string> keys)
        {
            ISession session = GetSession(context);

            if (session == null || keys == null)
            {
                return false;
            }

            var captured = new Dictionary<string, object>(StringComparer.Ordinal);

            try
            {
                foreach (string key in keys)
                {
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        captured[key] = ReadValue(session, key);
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                Log.Warning(ex, "The session could not be read into the user session snapshot.");
                return false;
            }

            lock (this.syncRoot)
            {
                foreach (KeyValuePair<string, object> pair in captured)
                {
                    this.values[pair.Key] = pair.Value;
                }

                this.IsCaptured = true;
            }

            return true;
        }

        /// <summary>
        ///     Reads a session value written through <c>SessionHelper.AddSessionKey</c> (JSON text), plain
        ///     <c>SetString</c> or <c>SetInt32</c>. Returns null when there is no session or the key is absent.
        /// </summary>
        [CLSCompliant(false)]
        public static object ReadSessionValue(HttpContext context, string key)
        {
            ISession session = GetSession(context);

            if (session == null || string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            try
            {
                return ReadValue(session, key);
            }
            catch (InvalidOperationException ex)
            {
                Log.Warning(ex, "Session key {Key} could not be read.", key);
                return null;
            }
        }

        private static ISession GetSession(HttpContext context)
        {
            if (context == null)
            {
                return null;
            }

            ISessionFeature feature = context.Features.Get<ISessionFeature>();

            if (feature == null || feature.Session == null)
            {
                return null;
            }

            return feature.Session.IsAvailable ? feature.Session : null;
        }

        private static object ReadValue(ISession session, string key)
        {
            byte[] stored;

            if (!session.TryGetValue(key, out stored) || stored == null)
            {
                return null;
            }

            if (stored.Length == 4 && !IsPrintableUtf8(stored))
            {
                // Integer written with ISession.SetInt32: 4 bytes, big-endian.
                return (stored[0] << 24) | (stored[1] << 16) | (stored[2] << 8) | stored[3];
            }

            string text = Encoding.UTF8.GetString(stored);

            try
            {
                return JsonConvert.DeserializeObject(text);
            }
            catch (JsonException)
            {
                // Plain text written directly through ISession.SetString.
                return text;
            }
        }

        private static bool IsPrintableUtf8(byte[] bytes)
        {
            foreach (byte b in bytes)
            {
                if (b < 0x20)
                {
                    return false;
                }
            }

            return true;
        }

        public override string ToString()
        {
            lock (this.syncRoot)
            {
                return string.Format(CultureInfo.InvariantCulture, "UserSessionSnapshot(captured={0}, keys={1})", this.IsCaptured, this.values.Count);
            }
        }
    }
}
