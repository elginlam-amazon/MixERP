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

using System.IO;

namespace MixERP.Net.Common.Helpers
{
    public static class PathHelper
    {
        private static bool IsBackslashPlatform
        {
            get { return Path.DirectorySeparatorChar == '\\'; }
        }

        public static string Combine(string path1, string path2)
        {
            string normalized = NormalizePhysicalPath(path2);

            if (!IsBackslashPlatform)
            {
                // On Unix a leading separator makes the path absolute; strip it so it is combined, as on Windows.
                normalized = normalized.TrimStart(Path.DirectorySeparatorChar);
            }

            return Path.Combine(path1, normalized);
        }

        /// <summary>
        ///     Normalizes directory separators to the platform separator. On Windows the leading separator is removed
        ///     (legacy behavior); on Unix an absolute path ("/var/...") keeps its root.
        /// </summary>
        public static string NormalizePhysicalPath(string path)
        {
            if (!IsBackslashPlatform)
            {
                return path.Replace("\\", "/");
            }

            string normalized = path.Replace("/", "\\");

            if (normalized.StartsWith("\\"))
            {
                normalized = normalized.Substring(1);
            }

            return normalized;
        }
    }
}
