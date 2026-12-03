using System;
using System.Collections.Generic;
using System.Linq;
using MixERP.Net.Common;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.TransactionViewFactory.Helpers;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        // The grid panel (AddGridPanel: <div style="width:100%;overflow:auto">) and the MixERPGridView
        // (AddGridView: ID, GridLines.None, AutoGenerateColumns=false, CssClass=GridViewCssClass, style,
        // RowDataBound) are rendered in TransactionView.razor.
        private MixERPGridView transactionGridView;
        private IList<MixERPGridColumn> gridColumns;
        private object gridDataSource;
        private int gridLoadCounter;

        private void BindGrid()
        {
            int userId = this.UserId;
            int officeId = this.OfficeId;

            DateTime from = Conversion.TryCastDate(this.dateFromText);
            DateTime to = Conversion.TryCastDate(this.dateToText);
            long tranId = Conversion.TryCastLong(this.tranIdInputText);
            string tranCode = this.tranCodeInputText;
            string book = this.bookInputText;
            string referenceNumber = this.referenceNumberInputText;
            string statementReference = this.statementReferenceInputText;
            string postedBy = this.postedByInputText;
            string office = this.officeInputText;
            string status = this.statusInputText;
            string verifiedBy = this.verifiedByInputText;
            string reason = this.reasonInputText;

            // GridViewColumnHelper.AddColumns(this.transactionGridView) ran when the grid was created.
            List<MixERPGridColumn> columns = new List<MixERPGridColumn>();
            GridViewColumnHelper.AddColumns(columns);

            // DataBind() enumerated the data source once; materialize it so re-renders do not query again.
            this.gridColumns = columns;
            this.gridDataSource = Data.Journal.GetJournalView(this.Catalog, userId, officeId, from, to, tranId, tranCode, book, referenceNumber, statementReference, postedBy, office, status, verifiedBy, reason).ToList();

            // Fresh grid DOM for every bind, so the client script binds the new rows exactly once.
            this.gridLoadCounter++;
            this.gridRebound = true;
        }
    }
}
