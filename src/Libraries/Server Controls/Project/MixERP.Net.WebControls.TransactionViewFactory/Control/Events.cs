using System.Threading.Tasks;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.Flag;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        /// <summary>
        ///     Raised by the FlagControl (FlagPopUnder) Update button after its OnClientClick ("return getSelectedItems();")
        ///     returned true, which wrote the selection into SelectedValuesHidden.
        /// </summary>
        private async Task Flag_Updated(FlagUpdatedEventArgs e)
        {
            int flagTypeId = e.FlagId;

            const string resource = "transactions.transaction_master";
            const string resourceKey = "transaction_master_id";

            int userId = this.UserId;

            // The hidden field value was posted back with the form; read it from the page.
            await this.ReadSelectedValuesAsync().ConfigureAwait(true);

            // The filter inputs were posted back too: pick up date values set by the jQuery datepicker.
            await this.ReadDatesAsync().ConfigureAwait(true);

            TransactionGovernor.Flags.CreateFlag(this.Catalog, userId, flagTypeId, resource, resourceKey, this.GetSelectedValues());

            this.BindGrid();
        }

        private async Task ShowButton_Click()
        {
            // A postback always carried the current input values, including the datepicker-set dates.
            await this.ReadDatesAsync().ConfigureAwait(true);

            this.BindGrid();
        }

        /// <summary>The original RowDataBound handler had no behaviour; it stays wired to the grid.</summary>
        private void TransactionGridView_RowDataBound(MixERPGridRowEventArgs e)
        {
        }
    }
}
