using System;
using System.Collections.ObjectModel;
using System.IO;
using Microsoft.AspNetCore.Http;
using MixERP.Net.ApplicationState.Cache;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MixERP.Net.WebControls.AttachmentFactory.Handlers
{
    /// <summary>
    ///     Undo-upload service (formerly the ASMX WebService/IHttpHandlerFactory registered as FileUploadHanlder.asmx).
    ///     <c>UndoUpload</c> is mapped at <c>POST /FileUploadHanlder.asmx/UndoUpload</c> by
    ///     <see cref="AttachmentFactoryEndpoints.MapAttachmentFactoryEndpoints" />.
    /// </summary>
    [CLSCompliant(false)]
    public class UploadService
    {
        private readonly HttpContext context;

        public UploadService(HttpContext context)
        {
            this.context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public bool UndoUpload(string uploadedFilesJson)
        {
            Collection<Entities.Core.Attachment> uploads = GetAttachmentCollection(uploadedFilesJson);

            string attachmentsDirectory =
                Helpers.ConfigurationHelper.GetAttachmentsDirectory(AppUsers.GetCurrentUserDB());

            string root = Path.GetFullPath(Helpers.ConfigurationHelper.MapPath(this.context, attachmentsDirectory));
            string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;

            foreach (Entities.Core.Attachment upload in uploads)
            {
                string path = Path.GetFullPath(Helpers.ConfigurationHelper.MapPath(this.context, attachmentsDirectory + upload.FilePath));

                // FilePath comes from the browser: only files inside the attachments directory may be deleted
                // (the upload handler only ever returns bare file names, so legitimate requests are unaffected).
                if (!path.StartsWith(rootWithSeparator, StringComparison.Ordinal))
                {
                    continue;
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            return true;
        }

        public static Collection<Entities.Core.Attachment> GetAttachmentCollection(string json)
        {
            Collection<Entities.Core.Attachment> details = new Collection<Entities.Core.Attachment>();

            if (string.IsNullOrWhiteSpace(json))
            {
                return details;
            }

            JToken result;

            // Keep ISO-8601-looking strings (comments, file names) as text: JavaScriptSerializer did not convert them.
            using (JsonTextReader reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                result = JToken.ReadFrom(reader);
            }

            if (result is JArray items)
            {
                foreach (JToken item in items)
                {
                    Entities.Core.Attachment detail = new Entities.Core.Attachment();
                    detail.Comment = (string)item["Comment"];
                    detail.FilePath = (string)item["FilePath"];
                    detail.OriginalFileName = (string)item["OriginalFileName"];

                    details.Add(detail);
                }
            }

            return details;
        }
    }
}
