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
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace MixERP.Net.Common.Helpers
{
    /// <summary>
    ///     Reads and writes the external legacy-format "&lt;configuration&gt;&lt;appSettings&gt;&lt;add key value/&gt;" files
    ///     (DbServer.config, Parameters.config, ...). The host appsettings.json key named by <c>configFileName</c>
    ///     holds the virtual path of the file.
    /// </summary>
    public static class ConfigurationHelper
    {
        public static string GetConfigurationValue(string configFileName, string sectionName)
        {
            if (configFileName == null)
            {
                return string.Empty;
            }

            string path = CommonConfiguration.MapPath(CommonConfiguration.GetAppSetting(configFileName));

            if (!File.Exists(path))
            {
                // OpenMappedExeConfiguration on a missing file yielded an empty configuration.
                return string.Empty;
            }

            XDocument config = XDocument.Load(path);
            XElement section = GetAppSettingsSection(config);

            if (section != null)
            {
                XElement setting = FindSetting(section, sectionName);

                if (setting != null)
                {
                    return (string)setting.Attribute("value") ?? string.Empty;
                }
            }

            return string.Empty;
        }

        public static string GetDbServerParameter(string key)
        {
            return GetConfigurationValue("DbServerConfigFileLocation", key);
        }

        public static string GetParameter(string key)
        {
            return GetConfigurationValue("ParameterConfigFileLocation", key);
        }


        public static string GetReportParameter(string key)
        {
            return GetConfigurationValue("ReportConfigFileLocation", key);
        }

        public static string GetResourceDirectory()
        {
            return CommonConfiguration.MapPath(CommonConfiguration.GetAppSetting("ResourceDirectory"));
        }

        public static string GetStockTransactionFactoryParameter(string key)
        {
            return GetConfigurationValue("StockTransactionFactoryConfigFileLocation", key);
        }

        public static string GetTransactionChecklistParameter(string key)
        {
            return GetConfigurationValue("TransactionChecklistConfigFileLocation", key);
        }

        public static string GetUpdaterParameter(string key)
        {
            return GetConfigurationValue("UpdaterConfigFileLocation", key);
        }


        public static string SetConfigurationValues(string configFileName, string sectionName, string value)
        {
            XDocument config = Load(configFileName);
            XElement section = GetAppSettingsSection(config);

            if (section != null)
            {
                XElement setting = FindSetting(section, sectionName);

                if (setting != null)
                {
                    setting.SetAttributeValue("value", value ?? string.Empty);
                }
            }

            Save(config, configFileName);

            return string.Empty;
        }

        public static void SetConfigurationValues(string configFileName,
            Collection<KeyValuePair<string, string>> sections)
        {
            XDocument config = Load(configFileName);
            XElement appsetting = GetAppSettingsSection(config);

            if (appsetting == null)
            {
                return;
            }

            if (sections != null && sections.Count > 0)
            {
                foreach (var section in sections)
                {
                    if (section.Key != null)
                    {
                        XElement setting = FindSetting(appsetting, section.Key);

                        if (setting != null)
                        {
                            setting.SetAttributeValue("value", section.Value ?? string.Empty);
                        }
                    }
                }
            }

            Save(config, configFileName);
        }

        private static XDocument Load(string path)
        {
            if (!File.Exists(path))
            {
                // A mapped configuration over a missing file was an empty <configuration/> that Save() wrote out.
                return new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("configuration"));
            }

            return XDocument.Load(path, LoadOptions.PreserveWhitespace);
        }

        private static XElement GetAppSettingsSection(XDocument config)
        {
            return config.Root == null ? null : config.Root.Element("appSettings");
        }

        /// <summary>
        ///     AppSettingsSection semantics: keys are case-insensitive and the last duplicate wins.
        /// </summary>
        private static XElement FindSetting(XElement section, string key)
        {
            return section.Elements("add")
                .LastOrDefault(e => string.Equals((string)e.Attribute("key"), key, StringComparison.OrdinalIgnoreCase));
        }

        private static void Save(XDocument config, string path)
        {
            config.Save(path, SaveOptions.DisableFormatting);
        }
    }
}
