using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        private const string ReadSelectedValuesScript =
            "(function(){var hidden=document.getElementById('SelectedValuesHidden');return hidden?hidden.value:'';})()";

        /// <summary>The value of the SelectedValuesHidden field (formerly HiddenField.Value posted back).</summary>
        private string selectedValuesHiddenValue;

        /// <summary>
        ///     Reads the hidden field written by the client script getSelectedItems(); this replaces the value that was
        ///     posted back with the form. The field itself (AddHiddenFields) is rendered in TransactionView.razor.
        /// </summary>
        private async Task<string> ReadSelectedValuesAsync()
        {
            try
            {
                this.selectedValuesHiddenValue = await this.JS.InvokeAsync<string>("eval", ReadSelectedValuesScript).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the last known value.
            }

            return this.selectedValuesHiddenValue;
        }
    }
}
