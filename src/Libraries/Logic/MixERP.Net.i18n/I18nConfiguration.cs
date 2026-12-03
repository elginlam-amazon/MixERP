using System;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace MixERP.Net.i18n
{
    /// <summary>
    /// Host bootstrap for MixERP.Net.i18n. The web host calls <see cref="Configure"/> once at startup
    /// to supply the application configuration (replaces Web.config appSettings), the content root
    /// path (used to resolve virtual paths) and the shared IMemoryCache (replaces the legacy process-wide default cache).
    /// </summary>
    public static class I18nConfiguration
    {
        private const string NotConfiguredMessage = "MixERP.Net.i18n: call I18nConfiguration.Configure(...) at startup";

        private static readonly object syncRoot = new object();
        private static IConfiguration configuration;
        private static string contentRootPath;
        private static IMemoryCache cache;
        private static IMemoryCache fallbackCache;

        public static void Configure(IConfiguration appConfiguration, string appContentRootPath, IMemoryCache memoryCache)
        {
            if (appConfiguration == null)
            {
                throw new ArgumentNullException(nameof(appConfiguration));
            }

            if (string.IsNullOrWhiteSpace(appContentRootPath))
            {
                throw new ArgumentNullException(nameof(appContentRootPath));
            }

            if (memoryCache == null)
            {
                throw new ArgumentNullException(nameof(memoryCache));
            }

            lock (syncRoot)
            {
                configuration = appConfiguration;
                contentRootPath = appContentRootPath;
                cache = memoryCache;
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

        internal static string ContentRootPath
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

        internal static IMemoryCache Cache
        {
            get
            {
                IMemoryCache value = cache;

                if (value != null)
                {
                    return value;
                }

                if (fallbackCache == null)
                {
                    lock (syncRoot)
                    {
                        if (fallbackCache == null)
                        {
                            fallbackCache = new MemoryCache(new MemoryCacheOptions());
                        }
                    }
                }

                return fallbackCache;
            }
        }

        /// <summary>
        /// Reads a former Web.config appSettings key. Supports both a top-level key and an "AppSettings" section.
        /// </summary>
        internal static string GetAppSetting(string key)
        {
            IConfiguration config = Configuration;
            return config[key] ?? config["AppSettings:" + key];
        }

        /// <summary>
        /// Non-throwing variant used for optional switches.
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
    }
}
