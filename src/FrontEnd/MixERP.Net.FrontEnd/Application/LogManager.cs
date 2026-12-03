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
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace MixERP.Net.FrontEnd.Application
{
    internal static class LogManager
    {
        /// <summary>
        ///     The catalog that AppUsers.GetCurrentUserDB() returned at Application_Start, where no user was signed in
        ///     (global login id 0 → an empty MetaLogin). There is no request at host startup, so the unauthenticated
        ///     login is read directly.
        /// </summary>
        private static string GetStartupCatalog()
        {
            return AppUsers.GetCurrent(0).Catalog;
        }

        private static string GetLogDirectory()
        {
            string path = DbConfig.GetMixERPParameter(GetStartupCatalog(), "ApplicationLogDirectory");

            if (string.IsNullOrWhiteSpace(path))
            {
                path = PageUtility.MapPath("~/Resource/Temp");
            }

            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            return path;
        }

        private static string GetLogFileName()
        {
            string applicationLogDirectory = GetLogDirectory();
            string filePath = Path.Combine(applicationLogDirectory,
                DateTime.Now.Date.ToShortDateString().Replace(@"/", "-"), "log.txt");
            return filePath;
        }

        private static LoggerConfiguration GetConfiguration()
        {
            string minimumLogLevel = DbConfig.GetMixERPParameter(GetStartupCatalog(), "MinimumLogLevel");

            LoggingLevelSwitch levelSwitch = new LoggingLevelSwitch();

            LogEventLevel logLevel;
            Enum.TryParse(minimumLogLevel, out logLevel);

            levelSwitch.MinimumLevel = logLevel;

            return
                new LoggerConfiguration().MinimumLevel.ControlledBy(levelSwitch)
                    .WriteTo.File(GetLogFileName(), rollingInterval: RollingInterval.Day);
        }

        internal static void IntializeLogger()
        {
            LoggerConfiguration configuration;
            Exception configurationError = null;

            try
            {
                configuration = GetConfiguration();
            }
            catch (Exception ex)
            {
                // The WebForms Application_Start failed (and was retried on the next request) when the database was
                // unreachable. A generic host would not start at all, and the sign-in page could not redirect to
                // /site/offline.html. Fall back to what the original used when the DB parameters are empty:
                // ~/Resource/Temp and the default (Verbose) level.
                configurationError = ex;
                configuration = GetFallbackConfiguration();
            }

            Log.Logger = configuration.CreateLogger();

            if (configurationError != null)
            {
                Log.Error("The logger configuration could not be read from the database. {Exception}.", configurationError);
            }

            Log.Information("Application started.");
        }

        private static LoggerConfiguration GetFallbackConfiguration()
        {
            string directory = PageUtility.MapPath("~/Resource/Temp");

            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string filePath = Path.Combine(directory, DateTime.Now.Date.ToShortDateString().Replace(@"/", "-"), "log.txt");

            LoggingLevelSwitch levelSwitch = new LoggingLevelSwitch { MinimumLevel = default(LogEventLevel) };

            return new LoggerConfiguration().MinimumLevel.ControlledBy(levelSwitch)
                .WriteTo.File(filePath, rollingInterval: RollingInterval.Day);
        }
    }
}