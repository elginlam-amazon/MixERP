using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;

namespace MixERP.Net.Utility.Installer.Helpers
{
    public static class ConfigurationHelper
    {
        public static string GetSiteName()
        {
            return ReadConfiguration("SiteName");
        }

        public static string GetPostgreSQL32()
        {
            return ReadConfiguration("PostgreSQL32");
        }

        public static string GetPostgreSQL64()
        {
            return ReadConfiguration("PostgreSQL64");
        }

        public static string GetPostgreSQLInstallationDirectory()
        {
            return ReadConfiguration("PostgreSQLInstallationDirectory");
        }

        public static string GetPostgreSQLBinDirectory()
        {
            string path = GetPostgreSQLInstallationDirectory();

            path = Path.Combine(path, "bin");

            return path;
        }

        public static string GetDownloadDirectory()
        {
            return ReadConfiguration("DownloadDirectory");
        }

        public static string GetExtractDirectory()
        {
            return ReadConfiguration("ExtractDirectory");
        }

        public static string GetInstallerManifest()
        {
            return ReadConfiguration("InstallerManifest");
        }

        public static string GetUpdaterManifest()
        {
            return ReadConfiguration("UpdaterManifest");
        }

        private static readonly Lazy<IConfiguration> Configuration = new Lazy<IConfiguration>(() =>
            new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build());

        public static string ReadConfiguration(string key)
        {
            string config = Configuration.Value["AppSettings:" + key];

            return config;
        }

        private static XElement FindAppSetting(XDocument document, string key)
        {
            XElement appSettings = document.Root?.Element("appSettings");

            if (appSettings == null)
            {
                return null;
            }

            return appSettings.Elements("add")
                .LastOrDefault(x => string.Equals((string)x.Attribute("key"), key, StringComparison.Ordinal));
        }

        public static string GetConfigurationValues(string configFileName, string sectionName)
        {
            string path = Path.GetFullPath(configFileName);

            if (!File.Exists(path))
            {
                return string.Empty;
            }

            XDocument document = XDocument.Load(path);
            XElement setting = FindAppSetting(document, sectionName);

            if (setting != null)
            {
                return (string)setting.Attribute("value") ?? string.Empty;
            }

            return string.Empty;
        }

        public static string SetConfigurationValues(string configFileName, string key, string value)
        {
            string path = Path.GetFullPath(configFileName);

            if (!File.Exists(path))
            {
                File.WriteAllText(path, "<?xml version=\"1.0\" encoding=\"utf-8\"?>" + Environment.NewLine + "<configuration />", new UTF8Encoding(true));
                return string.Empty;
            }

            XDocument document = XDocument.Load(path, LoadOptions.PreserveWhitespace);
            XElement setting = FindAppSetting(document, key);

            if (setting != null)
            {
                setting.SetAttributeValue("value", value);
                document.Save(path, SaveOptions.DisableFormatting);
            }

            return string.Empty;
        }
    }
}