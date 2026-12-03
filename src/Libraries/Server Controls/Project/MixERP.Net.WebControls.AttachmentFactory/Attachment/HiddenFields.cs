using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private static void CreateHiddenFields(HtmlContentBuilder container)
        {
            TagBuilder uploadedFilesHidden = new TagBuilder("input");
            uploadedFilesHidden.TagRenderMode = TagRenderMode.SelfClosing;
            uploadedFilesHidden.Attributes["type"] = "hidden";
            uploadedFilesHidden.Attributes["name"] = "UploadedFilesHidden";
            uploadedFilesHidden.Attributes["id"] = "UploadedFilesHidden";

            container.AppendHtml(uploadedFilesHidden);
        }
    }
}
