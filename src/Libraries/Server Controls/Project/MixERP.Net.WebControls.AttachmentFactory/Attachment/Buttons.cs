using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private static TagBuilder GetInputButton(string id, string value, string cssClass)
        {
            TagBuilder button = new TagBuilder("input");
            button.TagRenderMode = TagRenderMode.SelfClosing;
            button.Attributes["name"] = id;
            button.Attributes["type"] = "button";
            button.Attributes["id"] = id;
            button.Attributes["value"] = value;
            button.Attributes["class"] = cssClass;
            return button;
        }

        private void CreateButtons(HtmlContentBuilder container)
        {
            TagBuilder buttonContainer = new TagBuilder("div");
            buttonContainer.Attributes["class"] = "vpad8";
            CreateUploadButton(buttonContainer);
            CreateUndoButton(buttonContainer);
            this.CreatSaveButton(buttonContainer);

            container.AppendHtml(buttonContainer);
        }

        private static void CreateUndoButton(TagBuilder container)
        {
            container.InnerHtml.AppendHtml(GetInputButton("UndoButton", Titles.Undo, "ui small red button"));
        }

        private static void CreateUploadButton(TagBuilder container)
        {
            container.InnerHtml.AppendHtml(GetInputButton("UploadButton", Titles.Upload, "ui small blue button"));
        }

        private void CreatSaveButton(TagBuilder container)
        {
            // Visible = false in WebForms emitted nothing.
            if (!this.ShowSaveButton)
            {
                return;
            }

            container.InnerHtml.AppendHtml(GetInputButton("SaveButton", Titles.Save, "ui small green button"));
        }
    }
}
