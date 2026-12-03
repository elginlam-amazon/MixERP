using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private void CreateWarningLabel(HtmlContentBuilder container)
        {
            TagBuilder p = new TagBuilder("p");

            TagBuilder warningLabel = new TagBuilder("span");
            warningLabel.Attributes["id"] = "WarningLabel";
            warningLabel.Attributes["class"] = "big error";

            // HtmlGenericControl.InnerText is HTML-encoded.
            if (!string.IsNullOrEmpty(this.warningText))
            {
                warningLabel.InnerHtml.Append(this.warningText);
            }

            p.InnerHtml.AppendHtml(warningLabel);

            container.AppendHtml(p);
        }
    }
}
