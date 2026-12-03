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
using System.Linq;
using System.Xml.Linq;

namespace PetaPoco
{
    internal static class ConfigurationHelper
    {
        internal static string GetConfigurationValue(string configFileName, string sectionName)
        {
            if (configFileName == null)
            {
                return string.Empty;
            }

            string path = MapPath(PetaPocoConfiguration.GetAppSetting(configFileName));

            if (!File.Exists(path))
            {
                // OpenMappedExeConfiguration on a missing file yielded an empty configuration.
                return string.Empty;
            }

            XDocument config = XDocument.Load(path);
            XElement section = config.Root == null ? null : config.Root.Element("appSettings");

            if (section != null)
            {
                XElement setting = section.Elements("add")
                    .LastOrDefault(e => string.Equals((string)e.Attribute("key"), sectionName, StringComparison.OrdinalIgnoreCase));

                if (setting != null)
                {
                    return (string)setting.Attribute("value") ?? string.Empty;
                }
            }

            return string.Empty;
        }

        internal static string GetDbServerParameter(string key)
        {
            return GetConfigurationValue("DbServerConfigFileLocation", key);
        }

        /// <summary>
        /// Virtual-path mapping (legacy hosting MapPath equivalent): resolves an application-relative virtual path
        /// ("~/x", "/x" or "x") against the host content root.
        /// </summary>
        private static string MapPath(string virtualPath)
        {
            string relative = (virtualPath ?? string.Empty).Trim().TrimStart('~').TrimStart('/', '\\');
            relative = relative.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            return Path.Combine(PetaPocoConfiguration.ContentRootPath, relative);
        }
    }
}
