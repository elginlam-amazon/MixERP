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
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using MixERP.Net.Framework.Http;

namespace MixERP.Net.Common
{
    /// <summary>
    ///     Host bootstrap for MixERP.Net.Common. The web host calls <see cref="Configure" /> once at startup
    ///     to supply the application configuration (replaces Web.config appSettings) and the content root
    ///     path (replaces the legacy hosting environment virtual-path mapping).
    /// </summary>
    public static class CommonConfiguration
    {
        private const string NotConfiguredMessage = "MixERP.Net.Common: call CommonConfiguration.Configure(...) at startup";

        private static readonly object syncRoot = new object();
        private static IConfiguration configuration;
        private static string contentRootPath;
        private static string pathBase;

        public static bool IsConfigured
        {
            get { return configuration != null && contentRootPath != null; }
        }

        public static void Configure(IConfiguration appConfiguration, string appContentRootPath)
        {
            Configure(appConfiguration, appContentRootPath, null);
        }

        /// <param name="appConfiguration">The application configuration.</param>
        /// <param name="appContentRootPath">The host content root (physical application path).</param>
        /// <param name="appPathBase">
        ///     The application path base (virtual directory, e.g. "/erp"), used to resolve "~/" URLs and to map
        ///     virtual paths when no HTTP request is available. Null or empty means the application runs at the site root.
        /// </param>
        public static void Configure(IConfiguration appConfiguration, string appContentRootPath, string appPathBase)
        {
            if (appConfiguration == null)
            {
                throw new ArgumentNullException(nameof(appConfiguration));
            }

            if (string.IsNullOrWhiteSpace(appContentRootPath))
            {
                throw new ArgumentNullException(nameof(appContentRootPath));
            }

            lock (syncRoot)
            {
                configuration = appConfiguration;
                contentRootPath = appContentRootPath;
                pathBase = string.IsNullOrWhiteSpace(appPathBase) ? null : "/" + appPathBase.Trim().Trim('/');
            }
        }

        internal static IConfiguration Configuration
        {
            get
            {
                IConfiguration value = configuration;

                if (value == null)
                {
                    throw new InvalidOperationException(NotConfiguredMessage);
                }

                return value;
            }
        }

        public static string ContentRootPath
        {
            get
            {
                string value = contentRootPath;

                if (value == null)
                {
                    throw new InvalidOperationException(NotConfiguredMessage);
                }

                return value;
            }
        }

        /// <summary>
        ///     The path base supplied at startup, or null when none was configured.
        /// </summary>
        public static string ConfiguredPathBase
        {
            get { return pathBase; }
        }

        /// <summary>
        ///     Reads a former Web.config appSettings key. Supports both a top-level key and an "AppSettings" section.
        /// </summary>
        internal static string GetAppSetting(string key)
        {
            IConfiguration config = Configuration;
            return config[key] ?? config["AppSettings:" + key];
        }

        /// <summary>
        ///     Non-throwing variant of <see cref="GetAppSetting" />: returns null when the host has not configured the seam.
        /// </summary>
        internal static string TryGetAppSetting(string key)
        {
            IConfiguration config = configuration;

            if (config == null)
            {
                return null;
            }

            return config[key] ?? config["AppSettings:" + key];
        }

        /// <summary>
        ///     Virtual-path mapping (legacy hosting MapPath equivalent): resolves an application-relative virtual path
        ///     ("~/x", "/x" or "x") against the host content root.
        /// </summary>
        internal static string MapPath(string virtualPath)
        {
            string relative = StripPathBase((virtualPath ?? string.Empty).Trim()).TrimStart('~').TrimStart('/', '\\');
            relative = relative.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            return Path.Combine(ContentRootPath, relative);
        }

        /// <summary>
        ///     A rooted virtual path that includes the application path base ("/erp/Resource/x" for an application
        ///     at "/erp") maps below the content root, as HostingEnvironment.MapPath resolved virtual directories.
        /// </summary>
        private static string StripPathBase(string virtualPath)
        {
            if (!virtualPath.StartsWith("/", StringComparison.Ordinal))
            {
                return virtualPath;
            }

            string appPathBase = null;
            HttpContext context = HttpContextProvider.Current;

            if (context != null && context.Request.PathBase.HasValue)
            {
                appPathBase = context.Request.PathBase.Value;
            }

            if (string.IsNullOrEmpty(appPathBase))
            {
                appPathBase = pathBase;
            }

            if (string.IsNullOrEmpty(appPathBase) || appPathBase == "/")
            {
                return virtualPath;
            }

            appPathBase = appPathBase.TrimEnd('/');

            if (string.Equals(virtualPath, appPathBase, StringComparison.OrdinalIgnoreCase))
            {
                return "/";
            }

            if (virtualPath.StartsWith(appPathBase + "/", StringComparison.OrdinalIgnoreCase))
            {
                return virtualPath.Substring(appPathBase.Length);
            }

            return virtualPath;
        }
    }
}
