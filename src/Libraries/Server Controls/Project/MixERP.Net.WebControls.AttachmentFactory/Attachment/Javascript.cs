using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using ConfigurationHelper = MixERP.Net.WebControls.AttachmentFactory.Helpers.ConfigurationHelper;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        // The two scripts are embedded with these manifest names (see the .csproj LogicalName) and served by
        // MixERP.Net.Common's MapCommonEmbeddedScripts() endpoint (replaces [assembly: WebResource] + WebResource.axd).
        private const string AjaxFileUploadScript = "MixERP.Net.WebControls.AttachmentFactory.ajax-file-upload.js";
        private const string AttachmentFactoryScript = "MixERP.Net.WebControls.AttachmentFactory.AttachmentFactory.js";

        private void AddJavascript()
        {
            JSUtility.AddJSReference(this.Registry, AjaxFileUploadScript, "AttachmentAjaxFileUpload", typeof(Attachment));
            JSUtility.AddJSReference(this.Registry, AttachmentFactoryScript, "Attachment", typeof(Attachment));
        }

        private void RegisterJavascript()
        {
            string script = JSUtility.GetVar("allowedExtensions", ConfigurationHelper.GetAllowedExtensions(this.Catalog));

            script += "allowedExtensions = allowedExtensions.split(',');";
            script += JSUtility.GetVar("undoUploadServiceUrl", ConfigurationHelper.GetUndoUploadServiceUrl(this.Catalog));
            script += JSUtility.GetVar("uploadHandlerUrl", ConfigurationHelper.GetUploadHandlerUrl(this.Catalog));

            PageUtility.RegisterJavascript("AttachmentUserControl_Resources", script, this.Registry, true);
        }
    }
}
