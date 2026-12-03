using System.Globalization;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        private void SetDefaultValues()
        {
            if (this.TranId > 0)
            {
                this.tranIdInputText = this.TranId.ToString(CultureInfo.InvariantCulture);
            }

            // HtmlInputText.Value never returned null: an unset value read back as an empty string.
            this.tranCodeInputText = this.TranCode ?? string.Empty;
            this.bookInputText = this.Book ?? string.Empty;
            this.referenceNumberInputText = this.ReferenceNumber ?? string.Empty;
            this.statementReferenceInputText = this.StatementReference ?? string.Empty;
            this.postedByInputText = this.PostedBy ?? string.Empty;
            this.officeInputText = this.OfficeName ?? string.Empty;
            this.statusInputText = this.Status ?? string.Empty;
            this.verifiedByInputText = this.VerifiedBy ?? string.Empty;
            this.reasonInputText = this.Reason ?? string.Empty;
        }
    }
}
