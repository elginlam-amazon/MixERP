using MixERP.Net.Common;

namespace MixERP.Net.WebControls.Flag
{
    public partial class FlagControl
    {
        private bool scriptRegistrationChecked;
        private bool scriptRegisteredByEarlierMount;

        private void AddScript()
        {
            if (!this.scriptRegistrationChecked)
            {
                // The registry keeps the "flag" key for the whole circuit, so a registration that exists before this
                // instance registers means an earlier mount already delivered the script for other elements.
                this.scriptRegisteredByEarlierMount = this.Registry.IsStartupScriptRegistered("flag");
                this.scriptRegistrationChecked = true;
            }

            string script = this.GetScript();

            PageUtility.RegisterJavascript("flag", script, this.Registry, true);
        }

        private string GetScript()
        {
            string script = "$(document).ready(function() {" +
                            string.Format(System.Globalization.CultureInfo.InvariantCulture, "var flagPopunder = $('#{0}');var flagButton = $('#{1}');", this.ID, this.AssociatedControlId) +
                            "flagButton.click(function () {" +
                            "popUnder(flagPopunder, flagButton);" +
                            "});});";

            return script;
        }
    }
}
