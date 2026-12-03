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
using Microsoft.Extensions.Caching.Memory;
using MixERP.Net.Framework;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     One-time hand-off of a handled exception to the runtime error page when no session can carry it
    ///     (<c>Session["ex"]</c> replacement for interactive circuits and for the host's exception handler).
    ///     <para>
    ///         The exception information is kept in <see cref="IMemoryCache" /> under a random GUID token for
    ///         <see cref="Lifetime" /> and is bound to the signed-in user who raised it; the runtime error page reads it
    ///         with <see cref="Take" />, which removes it (one-time). The page is reached as
    ///         <c>/Site/RuntimeError?error=&lt;token&gt;</c> (<see cref="QueryKey" />).
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public static class RuntimeErrorTokens
    {
        /// <summary>
        ///     The query-string key of the token on the runtime error page.
        /// </summary>
        public const string QueryKey = "error";

        private const string CacheKeyPrefix = "MixERP.RuntimeError.";

        /// <summary>
        ///     How long an unread token stays valid.
        /// </summary>
        public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(2);

        /// <summary>
        ///     Stores the exception information and returns its one-time token.
        /// </summary>
        /// <param name="cache">The application memory cache.</param>
        /// <param name="exception">The handled exception.</param>
        /// <param name="owner">The identity name of the signed-in user (only this user can read the token).</param>
        public static string Store(IMemoryCache cache, Exception exception, string owner)
        {
            if (cache == null)
            {
                throw new ArgumentNullException(nameof(cache));
            }

            if (exception == null)
            {
                throw new ArgumentNullException(nameof(exception));
            }

            MixERPException mixERPException = exception as MixERPException;

            var info = new MixERPExceptionInfo
            {
                Message = exception.Message,
                Details = exception.ToString(),
                DBConstraintName = mixERPException != null ? mixERPException.DBConstraintName : null
            };

            string token = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture);

            cache.Set(CacheKeyPrefix + token, new Entry(info, owner ?? string.Empty), new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = Lifetime,
                Size = 1
            });

            return token;
        }

        /// <summary>
        ///     Reads and removes the exception information of the token. Returns null when the token is unknown, expired,
        ///     already read or belongs to another user.
        /// </summary>
        public static MixERPExceptionInfo Take(IMemoryCache cache, string token, string owner)
        {
            if (cache == null || string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            Guid parsed;

            if (!Guid.TryParseExact(token.Trim(), "N", out parsed))
            {
                return null;
            }

            string key = CacheKeyPrefix + parsed.ToString("N", CultureInfo.InvariantCulture);
            Entry entry;

            if (!cache.TryGetValue(key, out entry) || entry == null)
            {
                return null;
            }

            if (!string.Equals(entry.Owner, owner ?? string.Empty, StringComparison.Ordinal))
            {
                return null;
            }

            cache.Remove(key);
            return entry.Info;
        }

        private sealed class Entry
        {
            public Entry(MixERPExceptionInfo info, string owner)
            {
                this.Info = info;
                this.Owner = owner;
            }

            public MixERPExceptionInfo Info { get; }

            public string Owner { get; }
        }
    }
}
