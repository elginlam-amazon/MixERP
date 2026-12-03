using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private void AddHeaderCell(TagBuilder row, string width, string text, string cssClass = "")
        {
            TagBuilder cell = new TagBuilder("th");

            if (!string.IsNullOrWhiteSpace(width))
            {
                cell.Attributes["style"] = "width:" + width + ";";
            }

            if (!string.IsNullOrWhiteSpace(cssClass))
            {
                cell.Attributes["class"] = cssClass;
            }

            TagBuilder span = new TagBuilder("span");
            // HtmlGenericControl.InnerText is HTML-encoded.
            span.InnerHtml.Append(text ?? string.Empty);
            cell.InnerHtml.AppendHtml(span);

            row.InnerHtml.AppendHtml(cell);
        }

        private void CreateHeaderRow(TagBuilder table)
        {
            // TableRowSection.TableHeader renders the header row inside <thead>.
            TagBuilder thead = new TagBuilder("thead");
            TagBuilder header = new TagBuilder("tr");

            this.AddHeaderCell(header, "340px", Titles.Comment);
            this.AddHeaderCell(header, "50px", Titles.Upload, "nopadding");
            this.AddHeaderCell(header, "240px", Titles.Progress);
            this.AddHeaderCell(header, "", Titles.FilePath);

            thead.InnerHtml.AppendHtml(header);
            table.InnerHtml.AppendHtml(thead);
        }
    }
}
