using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        private const string ReadDatesScript =
            "(function(){function v(id){var e=document.getElementById(id);return e?e.value:null;}return [v('DateFromDateTextBox'),v('DateToDateTextBox')];})()";

        // The values of the filter inputs (formerly HtmlInputText.Value). The markup of AddTopPanel and its
        // Add*InputText / Add*DateTextBox / AddShowbutton helpers is in TransactionView.razor.
        private string bookInputText = string.Empty;
        private string officeInputText = string.Empty;
        private string postedByInputText = string.Empty;
        private string reasonInputText = string.Empty;
        private string referenceNumberInputText = string.Empty;
        private string statementReferenceInputText = string.Empty;
        private string statusInputText = string.Empty;
        private string tranCodeInputText = string.Empty;
        private string tranIdInputText = string.Empty;
        private string verifiedByInputText = string.Empty;

        /// <summary>The DateFromDateTextBox / DateToDateTextBox components.</summary>
        private DateTextBox dateFromDateTextBox;
        private DateTextBox dateToDateTextBox;

        /// <summary>The date texts, two-way bound to the date text boxes (formerly DateTextBox.Text).</summary>
        private string dateFromText;
        private string dateToText;

        /// <summary>
        ///     A postback always carried the current input values. The jQuery UI date picker and the ".date" keyboard
        ///     shortcuts set the input value through jQuery, which raises no native change event, so the bound text can
        ///     be stale: read both date inputs from the page and push changed values into the date text boxes before
        ///     they are used as filters.
        /// </summary>
        private async Task ReadDatesAsync()
        {
            string[] values;

            try
            {
                values = await this.JS.InvokeAsync<string[]>("eval", ReadDatesScript).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the bound values.
                return;
            }

            if (values == null || values.Length < 2)
            {
                return;
            }

            bool changed = false;

            if (values[0] != null && !string.Equals(values[0], this.dateFromText, StringComparison.Ordinal))
            {
                this.dateFromText = values[0];
                changed = true;
            }

            if (values[1] != null && !string.Equals(values[1], this.dateToText, StringComparison.Ordinal))
            {
                this.dateToText = values[1];
                changed = true;
            }

            if (changed)
            {
                // Re-render now so the DateTextBox components receive the new Text.
                await this.InvokeAsync(this.StateHasChanged).ConfigureAwait(true);
                await Task.Yield();
            }
        }
    }
}
