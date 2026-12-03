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
using System.Collections.Generic;
using System.Security.Cryptography;
using MixERP.Net.WebControls.StockTransactionViewFactory.Data.Models;

namespace MixERP.Net.WebControls.StockTransactionViewFactory.Helpers
{
    /// <summary>
    ///     One-time, in-process hand-off of a merge model from a Blazor circuit (which has no HTTP request and therefore
    ///     no session) to <see cref="StockTransactionViewEndpoints" />, which stores it in the session under "Product"
    ///     and redirects. Tokens are 128-bit random, single use and expire after five minutes.
    /// </summary>
    internal static class MergeHandoffStore
    {
        private static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(5);
        private static readonly ConcurrentDictionary<string, MergeHandoffEntry> Entries = new ConcurrentDictionary<string, MergeHandoffEntry>(StringComparer.Ordinal);

        internal static string Add(MergeModel model, string url, string userName)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            PurgeExpired();

            string token = RandomNumberGenerator.GetHexString(32, true);
            Entries[token] = new MergeHandoffEntry(model, url, userName, DateTimeOffset.UtcNow.Add(TimeToLive));
            return token;
        }

        internal static bool TryTake(string token, out MergeHandoffEntry entry)
        {
            entry = null;

            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            MergeHandoffEntry stored;

            if (!Entries.TryRemove(token, out stored))
            {
                return false;
            }

            if (stored.Expires < DateTimeOffset.UtcNow)
            {
                return false;
            }

            entry = stored;
            return true;
        }

        private static void PurgeExpired()
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;

            foreach (KeyValuePair<string, MergeHandoffEntry> pair in Entries)
            {
                if (pair.Value.Expires < now)
                {
                    MergeHandoffEntry removed;
                    Entries.TryRemove(pair.Key, out removed);
                }
            }
        }
    }

    internal sealed class MergeHandoffEntry
    {
        internal MergeHandoffEntry(MergeModel model, string url, string userName, DateTimeOffset expires)
        {
            this.Model = model;
            this.Url = url;
            this.UserName = userName;
            this.Expires = expires;
        }

        internal MergeModel Model { get; private set; }

        /// <summary>The resolved, local redirect target (path, query and fragment).</summary>
        internal string Url { get; private set; }

        /// <summary>The authenticated user that issued the token, or null when the circuit had no authenticated user.</summary>
        internal string UserName { get; private set; }

        internal DateTimeOffset Expires { get; private set; }
    }
}
