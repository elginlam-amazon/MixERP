using System;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.AttachmentFactory.Helpers
{
    public static class ConfigurationHelper
    {
        private const string configFile = "AttachmentFactoryConfigFileLocation";

        public static string GetAllowedExtensions(string catalog)
        {
            return DbConfig.GetAttachmentParameter(catalog, "AllowedExtensions");
        }

        public static string GetUploadHandlerUrl(string catalog)
        {
            string url = DbConfig.GetAttachmentParameter(catalog, "UploadHandlerUrl");
            return PageUtility.ResolveUrl(url);
        }

        public static string GetAttachmentsDirectory(string catalog)
        {
            string url = DbConfig.GetAttachmentParameter(catalog, "AttachmentsDirectory");
            return PageUtility.ResolveUrl(url);
        }

        public static string GetUndoUploadServiceUrl(string catalog)
        {
            string url = DbConfig.GetAttachmentParameter(catalog, "UndoUploadServiceUrl");
            return PageUtility.ResolveUrl(url);
        }

        /// <summary>
        ///     Maps an application-relative virtual path ("~/x", "/x" or "x", optionally prefixed with the request
        ///     path base) to a physical path below the content root, as Server.MapPath did. This is the same mapping
        ///     <see cref="FileSystemHelper.IsDirectoryWritable" /> applies, so files are written to the directory the
        ///     control's permission check probes. (A rooted virtual path such as "/Resource/Static/Attachments/" must
        ///     not be treated as a physical path on Linux.)
        /// </summary>
        [CLSCompliant(false)]
        public static string MapPath(HttpContext context, string virtualPath)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            string relative = (virtualPath ?? string.Empty).Trim();

            string pathBase = context.Request.PathBase.HasValue ? context.Request.PathBase.Value.TrimEnd('/') : string.Empty;

            if (!string.IsNullOrEmpty(pathBase) && relative.StartsWith(pathBase + "/", StringComparison.OrdinalIgnoreCase))
            {
                relative = relative.Substring(pathBase.Length);
            }

            relative = relative.TrimStart('~').TrimStart('/', '\\');
            relative = relative.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            IWebHostEnvironment environment = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
            return Path.Combine(environment.ContentRootPath, relative);
        }
    }
}
