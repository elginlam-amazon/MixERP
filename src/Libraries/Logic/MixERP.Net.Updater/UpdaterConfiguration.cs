using System;
using Microsoft.Extensions.Configuration;

namespace MixERP.Net.Updater
{
    /// <summary>
    ///     Host bootstrap for MixERP.Net.Updater. The web host calls <see cref="Configure" /> once at startup
    ///     to supply the application configuration (replaces the Web.config appSettings section).
    /// </summary>
    public static class UpdaterConfiguration
    {
        private const string NotConfiguredMessage = "MixERP.Net.Updater: call UpdaterConfiguration.Configure(...) at startup";

        private static readonly object syncRoot = new object();
        private static IConfiguration configuration;

        public static bool IsConfigured
        {
            get { return configuration != null; }
        }

        public static void Configure(IConfiguration appConfiguration)
        {
            if (appConfiguration == null)
            {
                throw new ArgumentNullException(nameof(appConfiguration));
            }

            lock (syncRoot)
            {
                configuration = appConfiguration;
            }
        }

        /// <summary>
        ///     Reads a former Web.config appSettings key. Supports both a top-level key and an "AppSettings" section.
        /// </summary>
        internal static string GetAppSetting(string key)
        {
            IConfiguration config = configuration;

            if (config == null)
            {
                throw new InvalidOperationException(NotConfiguredMessage);
            }

            return config[key] ?? config["AppSettings:" + key];
        }
    }
}
