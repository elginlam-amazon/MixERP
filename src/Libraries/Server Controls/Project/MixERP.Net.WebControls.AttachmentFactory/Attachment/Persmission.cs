using System;
using System.Globalization;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private void CheckPermission()
        {
            this.warningText = null;

            var folder = Helpers.ConfigurationHelper.GetAttachmentsDirectory(this.Catalog);
            var writable = FileSystemHelper.IsDirectoryWritable(folder);

            if (!writable)
            {
                this.warningText = String.Format(CultureInfo.CurrentUICulture, "The directory \"{0}\" is write protected", folder);
            }
        }
    }
}
