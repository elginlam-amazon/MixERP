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
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace MixERP.Net.FrontEnd.Infrastructure
{
    /// <summary>
    ///     Keeps the legacy mixed-case static asset URLs working (design decision 6). The WebForms host served
    ///     <c>/Scripts</c>, <c>/Static</c>, <c>/Stylesheets</c>, <c>/App_Themes</c>, <c>/bundles</c>, <c>/Views</c>,
    ///     <c>/Site/offline.html</c> and <c>/Reports/*.html</c> from IIS, which is case-insensitive. Those files now live in
    ///     <c>wwwroot</c> with lowercase top directories (<c>wwwroot/scripts</c>, ...), and Linux file systems are
    ///     case-sensitive. URLs stored in the database (<c>~/Static/images/...</c> logo paths), config files, CSS bundles
    ///     and module/library literals still use the legacy casing.
    ///     <para>
    ///         For GET/HEAD requests whose first segment is one of the legacy asset directories, this middleware resolves
    ///         the path case-insensitively against <c>wwwroot</c> and, when a file exists, rewrites <c>Request.Path</c> to
    ///         the physical casing before <c>UseStaticFiles()</c>. Requests that do not resolve to a file (for example the
    ///         <c>/Reports/{path}</c> and <c>/Site/...</c> pages) are left untouched.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public sealed class LegacyAssetPathRewriteMiddleware
    {
        private const int MaxCacheEntries = 20000;

        private static readonly HashSet<string> LegacyTopDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "scripts",
            "static",
            "stylesheets",
            "app_themes",
            "bundles",
            "views",
            "site",
            "reports"
        };

        private readonly ConcurrentDictionary<string, string> cache = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly RequestDelegate next;
        private readonly string webRootPath;

        public LegacyAssetPathRewriteMiddleware(RequestDelegate next, IWebHostEnvironment environment)
        {
            this.next = next;
            this.webRootPath = environment.WebRootPath;
        }

        public Task InvokeAsync(HttpContext context)
        {
            if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
            {
                string resolved = this.Resolve(context.Request.Path.Value);

                if (resolved != null)
                {
                    context.Request.Path = new PathString(resolved);
                }
            }

            return this.next(context);
        }

        /// <summary>
        ///     Returns the physical-cased request path for a legacy asset URL, or null when the path needs no rewrite
        ///     (not a legacy asset directory, already correctly cased, or no such file).
        /// </summary>
        internal string Resolve(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length < 2 || string.IsNullOrEmpty(this.webRootPath))
            {
                return null;
            }

            string[] segments = path.Substring(1).Split('/');

            if (segments.Length < 2 || !LegacyTopDirectories.Contains(segments[0]))
            {
                return null;
            }

            if (segments.Any(s => s.Length == 0 || s == "." || s == ".."))
            {
                return null;
            }

            string cached;

            if (this.cache.TryGetValue(path, out cached))
            {
                return cached;
            }

            string result = this.ResolveCaseInsensitive(segments);

            if (result != null && string.Equals(result, path, StringComparison.Ordinal))
            {
                result = null;
            }

            if (this.cache.Count < MaxCacheEntries)
            {
                this.cache[path] = result;
            }

            return result;
        }

        private string ResolveCaseInsensitive(string[] segments)
        {
            string current = this.webRootPath;
            var resolved = new List<string>(segments.Length);

            for (int i = 0; i < segments.Length; i++)
            {
                bool last = i == segments.Length - 1;
                string match = FindEntry(current, segments[i], last);

                if (match == null)
                {
                    return null;
                }

                resolved.Add(match);
                current = Path.Combine(current, match);
            }

            return "/" + string.Join("/", resolved);
        }

        private static string FindEntry(string directory, string name, bool isFile)
        {
            if (!Directory.Exists(directory))
            {
                return null;
            }

            string exact = Path.Combine(directory, name);

            if (isFile ? File.Exists(exact) : Directory.Exists(exact))
            {
                return name;
            }

            IEnumerable<string> entries = isFile ? Directory.EnumerateFiles(directory) : Directory.EnumerateDirectories(directory);

            foreach (string entry in entries)
            {
                string entryName = Path.GetFileName(entry);

                if (string.Equals(entryName, name, StringComparison.OrdinalIgnoreCase))
                {
                    return entryName;
                }
            }

            return null;
        }
    }
}
