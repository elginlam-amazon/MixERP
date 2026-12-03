namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        private bool disposed;

        /// <summary>
        ///     Text of the WarningLabel span (formerly the HtmlGenericControl warningLabel.InnerText).
        /// </summary>
        private string warningText;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
            }
        }

        private void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            this.warningText = null;
            this.disposed = true;
        }
    }
}
