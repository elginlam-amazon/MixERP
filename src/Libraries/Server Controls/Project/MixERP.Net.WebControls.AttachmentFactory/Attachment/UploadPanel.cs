using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private void CreateUploadPanel(HtmlContentBuilder container)
        {
            TagBuilder fileUploads = new TagBuilder("div");
            fileUploads.Attributes["id"] = "FileUploads";

            TagBuilder table = new TagBuilder("table");
            table.Attributes["class"] = "ui table";
            table.Attributes["style"] = "width:100%;";

            this.CreateHeaderRow(table);
            this.CreateRow(table);

            fileUploads.InnerHtml.AppendHtml(table);

            container.AppendHtml(fileUploads);
        }
    }
}
