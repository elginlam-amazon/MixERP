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


using MixERP.Net.Common;
using System;
using System.IO;

namespace MixERP.Net.Core.Modules.BackOffice.Services
{
    /// <summary>
    ///     <c>HttpServerUtility.MapPath</c> / <c>HostingEnvironment.MapPath</c> semantics for the module: the argument is
    ///     always a VIRTUAL path. <c>"~/x"</c> and <c>"/x"</c> (also <c>"\x"</c>) resolve against the host content root
    ///     (<see cref="PageUtility.MapPath" /> on the <c>"~/"</c> form, which also strips the application path base);
    ///     a relative <c>"x"</c> resolves against <paramref name="currentDirectory" /> (the directory of the former
    ///     .ashx/.asmx, as <c>Server.MapPath</c> did).
    /// </summary>
    /// <remarks>
    ///     <see cref="PageUtility.MapPath" /> treats a rooted argument as a physical path, so <c>"/Backups/"</c> would
    ///     map to the file-system root on Linux; this helper converts the legacy virtual forms first.
    /// </remarks>
    internal static class VirtualPathMapper
    {
        internal static string MapPath(string virtualPath, string currentDirectory = "/")
        {
            string path = (virtualPath ?? string.Empty).Trim();

            if (path.StartsWith("~", StringComparison.Ordinal))
            {
                return PageUtility.MapPath(path);
            }

            if (path.StartsWith("/", StringComparison.Ordinal) || path.StartsWith("\\", StringComparison.Ordinal))
            {
                return PageUtility.MapPath("~/" + path.TrimStart('/', '\\'));
            }

            string directory = (currentDirectory ?? "/").Trim().TrimStart('~').Trim('/', '\\');
            string combined = string.IsNullOrEmpty(directory) ? path : directory + "/" + path;

            return PageUtility.MapPath("~/" + combined);
        }

        /// <summary>
        ///     True when <paramref name="physicalPath" /> (after normalization) is the content root or below it.
        /// </summary>
        internal static bool IsUnderRoot(string physicalPath, string rootPath)
        {
            if (string.IsNullOrWhiteSpace(physicalPath) || string.IsNullOrWhiteSpace(rootPath))
            {
                return false;
            }

            string full = Path.GetFullPath(physicalPath);
            string root = Path.GetFullPath(rootPath);

            root = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            if (string.Equals(full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), root, comparison))
            {
                return true;
            }

            return full.StartsWith(root + Path.DirectorySeparatorChar, comparison);
        }
    }
}
