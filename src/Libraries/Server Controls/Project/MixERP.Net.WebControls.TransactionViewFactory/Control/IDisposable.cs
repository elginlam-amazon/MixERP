using System;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView : IDisposable
    {
        private bool disposed;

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

            // The WebForms child controls (panel, grid, hidden field, inputs, date text boxes, show button)
            // are now component state and component references owned by the renderer; release them.
            if (this.gridColumns != null)
            {
                this.gridColumns.Clear();
                this.gridColumns = null;
            }

            this.gridDataSource = null;
            this.transactionGridView = null;
            this.dateFromDateTextBox = null;
            this.dateToDateTextBox = null;
            this.selectedValuesHiddenValue = null;

            this.bookInputText = null;
            this.officeInputText = null;
            this.postedByInputText = null;
            this.reasonInputText = null;
            this.referenceNumberInputText = null;
            this.statementReferenceInputText = null;
            this.statusInputText = null;
            this.tranCodeInputText = null;
            this.tranIdInputText = null;
            this.verifiedByInputText = null;
            this.dateFromText = null;
            this.dateToText = null;

            this.disposed = true;
        }
    }
}
