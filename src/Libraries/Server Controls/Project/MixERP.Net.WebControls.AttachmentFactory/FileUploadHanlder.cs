using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using MixERP.Net.ApplicationState.Cache;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    /// <summary>
    ///     Upload handler (formerly the IHttpHandler registered as FileUploadHanlder.ashx in Web.config).
    ///     Mapped at <c>/FileUploadHanlder.ashx</c> by <see cref="AttachmentFactoryEndpoints.MapAttachmentFactoryEndpoints" />.
    /// </summary>
    [CLSCompliant(false)]
    public class FileUploadHanlder
    {
        public async Task ProcessRequestAsync(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            string attachmentsDirectory = Helpers.ConfigurationHelper.GetAttachmentsDirectory(AppUsers.GetCurrentUserDB());
            Collection<string> uploadedFiles = new Collection<string>();

            if (context.Request.HasFormContentType)
            {
                IFormCollection form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
                IFormFileCollection files = form.Files;

                if (files.Count > 0)
                {
                    List<string> allowedExtensions = this.GetAllowedExtensions();

                    for (int i = 0; i < files.Count; i++)
                    {
                        IFormFile file = files[i];

                        // Some clients post the full client path (C:\fakepath\a.pdf). On Windows the original
                        // Path.GetFileName stripped it; on Linux backslashes are not separators, so normalize first.
                        string clientFileName = Path.GetFileName((file.FileName ?? string.Empty).Replace('\\', '/'));
                        string extension = Path.GetExtension(clientFileName);

                        if (allowedExtensions.Contains(extension.Replace(".", "")))
                        {
                            string fileName = this.RandomNumber().ToString(CultureInfo.InvariantCulture) + "_" + clientFileName;
                            string savePath = Helpers.ConfigurationHelper.MapPath(context, Path.Combine(attachmentsDirectory, fileName));

                            using (FileStream stream = new FileStream(savePath, FileMode.Create, FileAccess.Write, FileShare.None))
                            {
                                await file.CopyToAsync(stream, context.RequestAborted).ConfigureAwait(false);
                            }

                            uploadedFiles.Add(fileName);
                        }
                    }
                }
            }

            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync(string.Join(",", uploadedFiles), context.RequestAborted).ConfigureAwait(false);
        }

        private List<string> GetAllowedExtensions()
        {
            return Helpers.ConfigurationHelper.GetAllowedExtensions(AppUsers.GetCurrentUserDB()).Split(',').ToList();
        }

        private int RandomNumber()
        {
            return Random.Shared.Next(9999999);
        }
    }
}
