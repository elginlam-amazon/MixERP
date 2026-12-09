using System;
using Microsoft.AspNetCore.Mvc;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common.Helpers;
using MixERP.Net.WebControls.Common.ScriptServices;
using System.Collections.ObjectModel;

namespace MixERP.Net.WebControls.AttachmentFactory.Handlers
{
    // Former ASMX service mapped to FileUploadHanlder.asmx in Web.config. The ASMX handler-factory plumbing is replaced
    // by the attribute route below.
    [Route("FileUploadHanlder.asmx/[action]")]
    [CLSCompliant(false)]
    public class UploadService : ScriptServiceController
    {
        [HttpPost]
        public bool UndoUpload(string uploadedFilesJson)
        {
            Collection<Entities.Core.Attachment> uploads = GetAttachmentCollection(uploadedFilesJson);

            string attachmentsDirectory =
                Helpers.ConfigurationHelper.GetAttachmentsDirectory(AppUsers.GetCurrentUserDB());

            foreach (Entities.Core.Attachment upload in uploads)
            {
                string path = this.Server.MapPath(attachmentsDirectory + upload.FilePath);

                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }

            return true;
        }

        public static Collection<Entities.Core.Attachment> GetAttachmentCollection(string json)
        {
            Collection<Entities.Core.Attachment> details = new Collection<Entities.Core.Attachment>();
            dynamic result = JSONHelper.DeserializeUntyped(json);

            if (result != null)
            {
                foreach (dynamic item in result)
                {
                    Entities.Core.Attachment detail = new Entities.Core.Attachment();
                    detail.Comment = item["Comment"];
                    detail.FilePath = item["FilePath"];
                    detail.OriginalFileName = item["OriginalFileName"];

                    details.Add(detail);
                }
            }

            return details;
        }
    }
}