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
using Microsoft.Extensions.Caching.Memory;

namespace MixERP.Net.Framework
{
    /// <summary>
    ///     Application-wide default cache. Backed by <see cref="IMemoryCache" />.
    ///     The host should call <see cref="Configure" /> once at startup with the DI singleton
    ///     (<c>CacheFactory.Configure(app.Services.GetRequiredService&lt;IMemoryCache&gt;())</c>).
    ///     When not configured (tools, tests, updater), a process-wide local cache is used.
    ///     Entries never expire, matching the original empty CacheItemPolicy.
    /// </summary>
    public static class CacheFactory
    {
        private static IMemoryCache cache;
        private static readonly Lazy<IMemoryCache> FallbackCache =
            new Lazy<IMemoryCache>(() => new MemoryCache(new MemoryCacheOptions()), LazyThreadSafetyMode.ExecutionAndPublication);

        private static IMemoryCache CurrentCache
        {
            get { return Volatile.Read(ref cache) ?? FallbackCache.Value; }
        }

        public static void Configure(IMemoryCache memoryCache)
        {
            if (memoryCache == null)
            {
                throw new ArgumentNullException(nameof(memoryCache));
            }

            Volatile.Write(ref cache, memoryCache);
        }

        public static void AddToDefaultCache(string key, object value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            if (value == null)
            {
                return;
            }

            //Adds the item when absent and overwrites it when present.
            //No expiration policy is applied (same as the original empty CacheItemPolicy).
            CurrentCache.Set(key, value);
        }

        public static object GetFromDefaultCacheByKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            object value;
            return CurrentCache.TryGetValue(key, out value) ? value : null;
        }
    }
}