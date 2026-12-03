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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Core.Modules.BackOffice.Services;
using SkiaSharp;
using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace MixERP.Net.Core.Modules.BackOffice.Handlers
{
    /// <summary>
    ///     Was <c>Handlers/ImageHandler.ashx</c> (IHttpHandler, System.Drawing). GET
    ///     <c>/Modules/BackOffice/Handlers/ImageHandler.ashx?Path=&lt;virtual path&gt;&amp;W=&lt;width&gt;&amp;H=&lt;height&gt;</c>
    ///     returns the image resized with SkiaSharp (<see cref="ImageHelper.GetResizedImage" />). A file that is not a
    ///     decodable image is replaced by <c>static/images/document.png</c> of the host web root. A missing file returns an
    ///     empty 200 response (legacy behaviour). Paths that map outside the content root are refused with 404
    ///     (<c>Server.MapPath</c> refused them before).
    /// </summary>
    [CLSCompliant(false)]
    public static class ImageHandlerEndpoint
    {
        public const string Pattern = "/Modules/BackOffice/Handlers/ImageHandler.ashx";

        private const string HandlerDirectory = "/Modules/BackOffice/Handlers/";

        public static IEndpointConventionBuilder MapBackOfficeImageHandler(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            return endpoints.MapGet(Pattern, (Func<HttpContext, IWebHostEnvironment, Task>)ProcessImageAsync).RequireAuthorization();
        }

        private static async Task ProcessImageAsync(HttpContext context, IWebHostEnvironment environment)
        {
            string path = string.Empty;
            int width = 0;
            int height = 0;

            string queryPath = context.Request.Query["Path"];
            string queryWidth = context.Request.Query["W"];
            string queryHeight = context.Request.Query["H"];

            if (!string.IsNullOrWhiteSpace(queryPath))
            {
                path = Conversion.TryCastString(queryPath);
            }

            if (!string.IsNullOrWhiteSpace(queryWidth))
            {
                width = Convert.ToInt32(queryWidth, CultureInfo.InvariantCulture);
            }

            if (!string.IsNullOrWhiteSpace(queryHeight))
            {
                height = Convert.ToInt32(queryHeight, CultureInfo.InvariantCulture);
            }

            context.Response.Clear();

            string physicalPath = Path.GetFullPath(VirtualPathMapper.MapPath(path, HandlerDirectory));

            if (!VirtualPathMapper.IsUnderRoot(physicalPath, environment.ContentRootPath))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            if (!File.Exists(physicalPath))
            {
                return;
            }

            FileInfo file = new FileInfo(physicalPath);

            SKBitmap originalImage = Decode(physicalPath);

            if (originalImage == null)
            {
                originalImage = Decode(GetFallbackImagePath(environment));
            }

            if (originalImage == null)
            {
                //Neither the file nor the fallback image could be decoded (System.Drawing threw here before).
                throw new InvalidOperationException("Could not load the image " + path + ".");
            }

            byte[] buffer;

            using (originalImage)
            {
                buffer = ImageHelper.GetResizedImage(originalImage, width, height);
            }

            DateTime now = DateTime.Now;

            context.Response.ContentType = ImageHelper.GetContentType(file.Extension);
            context.Response.Headers.CacheControl = "public, max-age=2592000";
            context.Response.Headers.Expires = now.AddMonths(1).ToUniversalTime().ToString("R", CultureInfo.InvariantCulture);
            context.Response.Headers["Last-Modified"] = now.ToShortDateString();

            if (buffer != null)
            {
                await context.Response.Body.WriteAsync(buffer, 0, buffer.Length, context.RequestAborted);
            }
        }

        private static SKBitmap Decode(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return null;
            }

            try
            {
                return SKBitmap.Decode(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                return null;
            }
        }

        /// <summary>
        ///     <c>~/Static/images/document.png</c> of the WebForms site, now served from the host <c>wwwroot/static/images/</c>.
        /// </summary>
        private static string GetFallbackImagePath(IWebHostEnvironment environment)
        {
            string webRoot = environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
            }

            return Path.Combine(webRoot, "static", "images", "document.png");
        }
    }
}
