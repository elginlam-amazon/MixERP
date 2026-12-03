using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.Flag
{
    public partial class FlagControl
    {
        /// <summary>
        ///     Raised when the Update button is clicked (and the OnClientClick guard did not return false).
        ///     Replaces <c>public event FlagUpdated Updated</c> (delegate <c>(object sender, FlagUpdatedEventArgs e)</c>).
        /// </summary>
        [Parameter]
        public EventCallback<FlagUpdatedEventArgs> Updated { get; set; }

        private async Task ButtonOnClick()
        {
            // WebForms rendered OnClientClick as the submit button's onclick attribute: returning false
            // cancelled the postback (and therefore the Updated event).
            if (!await this.RunClientClickAsync().ConfigureAwait(true))
            {
                return;
            }

            if (this.Updated.HasDelegate)
            {
                await this.Updated.InvokeAsync(new FlagUpdatedEventArgs(this.GetFlagTypeId())).ConfigureAwait(true);
            }
        }

        /// <summary>
        ///     Evaluates the OnClientClick script as a function body in the browser.
        /// </summary>
        /// <returns>False only when the script returned false (postback cancelled), otherwise true.</returns>
        private async Task<bool> RunClientClickAsync()
        {
            if (string.IsNullOrWhiteSpace(this.OnClientClick))
            {
                return true;
            }

            try
            {
                JsonElement result = await this.JS.InvokeAsync<JsonElement>("eval", "(function(){" + this.OnClientClick + "})()").ConfigureAwait(true);
                return result.ValueKind != JsonValueKind.False;
            }
            catch (JSDisconnectedException)
            {
                // No browser to run the guard in: treat as cancelled.
                return false;
            }
            catch (JSException)
            {
                // An exception thrown by an inline onclick handler did not cancel the WebForms postback.
                return true;
            }
        }

        private int GetFlagTypeId()
        {
            int flagTypeId = Conversion.TryCastInteger(this.selectedFlagTypeValue);
            return flagTypeId;
        }
    }
}
