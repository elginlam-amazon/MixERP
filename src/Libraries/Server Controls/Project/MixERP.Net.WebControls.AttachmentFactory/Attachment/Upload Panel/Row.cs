using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private static void CreateCommentCell(TagBuilder row, int index)
        {
            TagBuilder cell = new TagBuilder("td");

            string id = "CommentTextBox" + index.ToString(CultureInfo.InvariantCulture);

            TagBuilder commentTextBox = new TagBuilder("input");
            commentTextBox.TagRenderMode = TagRenderMode.SelfClosing;
            commentTextBox.Attributes["name"] = id;
            commentTextBox.Attributes["type"] = "text";
            commentTextBox.Attributes["id"] = id;
            commentTextBox.Attributes["class"] = "comment";

            cell.InnerHtml.AppendHtml(commentTextBox);
            row.InnerHtml.AppendHtml(cell);
        }

        private static void CreateFilePathCell(TagBuilder row, int index)
        {
            TagBuilder cell = new TagBuilder("td");

            TagBuilder path = new TagBuilder("p");
            path.Attributes["id"] = "FilePath" + index.ToString(CultureInfo.InvariantCulture);
            path.Attributes["class"] = "path";

            cell.InnerHtml.AppendHtml(path);
            row.InnerHtml.AppendHtml(cell);
        }

        private static void CreateProgressCell(TagBuilder row, int index)
        {
            TagBuilder cell = new TagBuilder("td");

            TagBuilder progress = new TagBuilder("progress");
            progress.Attributes["id"] = "Progress" + index.ToString(CultureInfo.InvariantCulture);
            progress.Attributes["value"] = "0";
            progress.Attributes["max"] = "100";
            progress.Attributes["style"] = "width: 100%;";

            cell.InnerHtml.AppendHtml(progress);
            row.InnerHtml.AppendHtml(cell);
        }

        private void CreateRow(TagBuilder table)
        {
            if (this.Count.Equals(0))
            {
                this.Count = 5;
            }

            TagBuilder tbody = new TagBuilder("tbody");

            for (int i = 0; i < this.Count; i++)
            {
                TagBuilder row = new TagBuilder("tr");
                row.Attributes["class"] = "ui form";

                CreateCommentCell(row, i);
                CreateUploadCell(row, i);
                CreateProgressCell(row, i);
                CreateFilePathCell(row, i);

                tbody.InnerHtml.AppendHtml(row);
            }

            table.InnerHtml.AppendHtml(tbody);
        }

        private static void CreateUploadCell(TagBuilder row, int index)
        {
            TagBuilder cell = new TagBuilder("td");

            TagBuilder file = new TagBuilder("input");
            file.TagRenderMode = TagRenderMode.SelfClosing;
            // The name must be "file": ajax-file-upload.js posts formData.append($(this).attr("name"), ...).
            file.Attributes["name"] = "file";
            file.Attributes["type"] = "file";
            file.Attributes["id"] = "FileUpload" + index.ToString(CultureInfo.InvariantCulture);
            file.Attributes["class"] = "hidden upload";
            cell.InnerHtml.AppendHtml(file);

            string browseId = "BrowseButton" + index.ToString(CultureInfo.InvariantCulture);
            TagBuilder browseButton = new TagBuilder("input");
            browseButton.TagRenderMode = TagRenderMode.SelfClosing;
            browseButton.Attributes["name"] = browseId;
            browseButton.Attributes["type"] = "button";
            browseButton.Attributes["id"] = browseId;
            browseButton.Attributes["value"] = Titles.Browse;
            browseButton.Attributes["class"] = "browse ui small blue button";
            cell.InnerHtml.AppendHtml(browseButton);

            row.InnerHtml.AppendHtml(cell);
        }
    }
}
