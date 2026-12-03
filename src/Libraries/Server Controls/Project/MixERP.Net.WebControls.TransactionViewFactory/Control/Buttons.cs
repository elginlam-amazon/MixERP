using System.Globalization;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        // The button markup (AddButtons: AddAddButton, AddFlagButton, AddApproveButton, AddRejectButton,
        // AddPrintButton, each rendered only when its Display* parameter is true) is in TransactionView.razor.

        /// <summary>The client-side onclick of the AddNewButton (AddAddButton).</summary>
        private string GetAddButtonOnClick()
        {
            return string.Format(CultureInfo.InvariantCulture, "window.location='{0}'", this.AddNewPath);
        }
    }
}
