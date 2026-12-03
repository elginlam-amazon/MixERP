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

using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using MixERP.Net.Framework.Http;
using Newtonsoft.Json;

namespace MixERP.Net.Common.Helpers
{
    /// <summary>
    ///     Session helpers over ASP.NET Core <see cref="ISession" />. ISession stores bytes only, so values are
    ///     stored as JSON text. The host must register <c>AddSession()</c> and <c>UseSession()</c>; without a session
    ///     (no session middleware, or interactive Blazor rendering with no HTTP request) the helpers do nothing.
    /// </summary>
    public static class SessionHelper
    {
        public static void RemoveSessionKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            ISession session = GetSession();

            if (session != null && session.Keys != null && ContainsKey(session, key))
            {
                session.Remove(key);
            }
        }

        public static void AddSessionKey(string key, object value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            ISession session = GetSession();
            if (session != null)
            {
                // Both legacy branches (indexer set / Add) simply stored the value under the key.
                session.SetString(key, JsonConvert.SerializeObject(value));
            }
        }

        /// <summary>
        ///     Returns the value stored under the key (deserialized from its JSON form: strings, numbers, booleans,
        ///     or a JToken for objects and arrays), or null when the key is absent. Use <see cref="GetSessionKey{T}" />
        ///     for a typed value.
        /// </summary>
        public static object GetSessionKey(string key)
        {
            string json = GetStoredJson(key);

            if (json == null)
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject(json);
            }
            catch (JsonException)
            {
                // Plain text written directly through ISession.SetString.
                return json;
            }
        }

        public static T GetSessionKey<T>(string key)
        {
            string json = GetStoredJson(key);

            if (json == null)
            {
                return default(T);
            }

            return JsonConvert.DeserializeObject<T>(json);
        }

        private static string GetStoredJson(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            ISession session = GetSession();
            byte[] stored;

            if (session == null || !session.TryGetValue(key, out stored) || stored == null)
            {
                return null;
            }

            if (stored.Length == 4 && !IsPrintableUtf8(stored))
            {
                // Integer written with ISession.SetInt32 (e.g. InvalidPasswordAttempts): 4 bytes, big-endian.
                int value = (stored[0] << 24) | (stored[1] << 16) | (stored[2] << 8) | stored[3];
                return value.ToString(CultureInfo.InvariantCulture);
            }

            return Encoding.UTF8.GetString(stored);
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

        private static ISession GetSession()
        {
            return PageUtility.GetSession(HttpContextProvider.Current);
        }

        private static bool ContainsKey(ISession session, string key)
        {
            byte[] value;
            return session.TryGetValue(key, out value) && value != null;
        }
    }
}
