using System.Threading.Tasks;
using Microsoft.JSInterop;
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.TransactionViewFactory
{
    public partial class TransactionView
    {
        /// <summary>The script is a static web asset of this Razor class library (formerly an embedded WebResource).</summary>
        private const string ScriptUrl = "~/_content/MixERP.Net.WebControls.TransactionViewFactory/TransactionViewFactory.js";

        private const string ScriptKey = "TransactionView";

        /// <summary>Binds the print button, flag colours, preview buttons and row selection of the current grid DOM.</summary>
        private const string InitializeScript = "if (typeof transactionViewInit === 'function') { transactionViewInit(); }";

        private bool scriptRegistrationChecked;
        private bool scriptRegisteredByEarlierMount;

        /// <summary>
        ///     Registers TransactionViewFactory.js under the key "TransactionView" (formerly JSUtility.AddJSReference with the
        ///     WebResource.axd URL of the embedded script).
        /// </summary>
        private void AddJavascript()
        {
            if (!this.scriptRegistrationChecked)
            {
                // The registry keeps the key for the whole circuit, so a registration that exists before this
                // instance registers means an earlier mount already delivered the script for other elements.
                this.scriptRegisteredByEarlierMount = this.Registry.IsStartupScriptRegistered(ScriptKey);
                this.scriptRegistrationChecked = true;
            }

            string script = "<script type='text/javascript' src='" + this.ResolveUrl(ScriptUrl) + "'></script>";
            PageUtility.RegisterJavascript(ScriptKey, script, this.Registry, false);
        }

        private async Task InitializeClientScriptAsync()
        {
            await this.JS.InvokeVoidAsync("eval", InitializeScript).ConfigureAwait(true);
        }
    }
}
