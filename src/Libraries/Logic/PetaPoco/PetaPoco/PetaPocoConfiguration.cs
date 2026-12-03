using System;
using System.Data.Common;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace PetaPoco
{
    /// <summary>
    /// Host bootstrap for PetaPoco. The web host calls <see cref="Configure"/> once at startup to supply
    /// the application configuration (replaces Web.config appSettings/connectionStrings) and the content
    /// root path (used to resolve virtual paths such as the DbServer.config location).
    /// </summary>
    public static class PetaPocoConfiguration
    {
        private const string NotConfiguredMessage = "PetaPoco: call PetaPocoConfiguration.Configure(...) at startup";
        private const string NpgsqlProviderName = "Npgsql";

        private static readonly object syncRoot = new object();
        private static IConfiguration configuration;
        private static string contentRootPath;
        private static volatile bool providerFactoriesRegistered;

        public static void Configure(IConfiguration appConfiguration, string appContentRootPath)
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
            }

            EnsureProviderFactoriesRegistered();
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

        /// <summary>
        /// Reads a former Web.config appSettings key. Supports both a top-level key and an "AppSettings" section.
        /// </summary>
        internal static string GetAppSetting(string key)
        {
            IConfiguration config = Configuration;
            return config[key] ?? config["AppSettings:" + key];
        }

        /// <summary>
        /// Registers the ADO.NET provider factories PetaPoco resolves by invariant name. .NET Framework read these
        /// from machine.config; modern .NET requires explicit registration. Thread-safe and idempotent.
        /// </summary>
        public static void EnsureProviderFactoriesRegistered()
        {
            if (providerFactoriesRegistered)
            {
                return;
            }

            lock (syncRoot)
            {
                if (providerFactoriesRegistered)
                {
                    return;
                }

                if (!DbProviderFactories.TryGetFactory(NpgsqlProviderName, out _))
                {
                    DbProviderFactories.RegisterFactory(NpgsqlProviderName, NpgsqlFactory.Instance);
                }

                providerFactoriesRegistered = true;
            }
        }
    }
}
