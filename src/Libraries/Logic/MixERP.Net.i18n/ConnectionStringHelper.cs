using Npgsql;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace MixERP.Net.i18n
{
    internal static class ConnectionStringHelper
    {
        public static string GetConnectionString()
        {
            string host = GetDbServerParameter("Server");
            string database = GetDbServerParameter("Database");
            string userId = GetDbServerParameter("UserId");
            string password = GetDbServerParameter("Password");
            int port = int.Parse(GetDbServerParameter("Port"));

            return GetConnectionString(host, database, userId, password, port);
        }

        private static string GetDbServerParameter(string keyName)
        {
            return GetConfigurationValue("DbServerConfigFileLocation", keyName);
        }

        private static string GetConfigurationValue(string configFileName, string sectionName)
        {
            if (configFileName == null)
            {
                return string.Empty;
            }

            string path = MapPath(I18nConfiguration.GetAppSetting(configFileName));

            if (!File.Exists(path))
            {
                // OpenMappedExeConfiguration on a missing file yields an empty configuration.
                return string.Empty;
            }

            XDocument config = XDocument.Load(path);
            XElement section = config.Root == null ? null : config.Root.Element("appSettings");

            if (section != null)
            {
                XElement setting = section.Elements("add")
                    .LastOrDefault(e => string.Equals((string)e.Attribute("key"), sectionName, System.StringComparison.OrdinalIgnoreCase));

                if (setting != null)
                {
                    return (string)setting.Attribute("value") ?? string.Empty;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Virtual-path mapping (legacy hosting MapPath equivalent): resolves an application-relative virtual path
        /// ("~/x", "/x" or "x") against the host content root.
        /// </summary>
        private static string MapPath(string virtualPath)
        {
            string relative = (virtualPath ?? string.Empty).Trim().TrimStart('~').TrimStart('/', '\\');
            relative = relative.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            return Path.Combine(I18nConfiguration.ContentRootPath, relative);
        }

        private static string GetConnectionString(string host, string database, string username, string password,
            int port)
        {
            NpgsqlConnectionStringBuilder connectionStringBuilder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Database = database,
                Username = username,
                Password = password,
                Port = port,
                Pooling = true,
                SslMode = SslMode.Prefer,
                MinPoolSize = 10,
                MaxPoolSize = 100,
                ApplicationName = "MixERP"
            };

            return connectionStringBuilder.ConnectionString;
        }
    }
}