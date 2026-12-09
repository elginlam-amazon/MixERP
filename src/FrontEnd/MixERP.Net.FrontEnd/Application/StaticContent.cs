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

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.StaticFiles;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     The site's static assets are served from their historical folders under the content root (Scripts,
    ///     Stylesheets, Static, Modules/*/Scripts ...). Only web asset types are served, so configuration files,
    ///     SQL scripts, sources and binaries in the same folders stay private, as IIS request filtering did.
    /// </summary>
    internal static class StaticContent
    {
        private static readonly string[] AllowedExtensions =
        {
            ".js", ".css", ".map", ".html", ".htm", ".txt", ".png", ".jpg", ".jpeg", ".gif", ".svg", ".ico",
            ".woff", ".woff2", ".ttf", ".eot", ".otf"
        };

        internal static StaticFileOptions GetOptions(IWebHostEnvironment environment)
        {
            FileExtensionContentTypeProvider all = new FileExtensionContentTypeProvider();
            FileExtensionContentTypeProvider allowed = new FileExtensionContentTypeProvider();
            allowed.Mappings.Clear();

            foreach (string extension in AllowedExtensions)
            {
                string contentType;

                if (all.Mappings.TryGetValue(extension, out contentType))
                {
                    allowed.Mappings[extension] = contentType;
                }
            }

            return new StaticFileOptions
            {
                FileProvider = environment.ContentRootFileProvider,
                ContentTypeProvider = allowed,
                ServeUnknownFileTypes = false
            };
        }
    }
}
