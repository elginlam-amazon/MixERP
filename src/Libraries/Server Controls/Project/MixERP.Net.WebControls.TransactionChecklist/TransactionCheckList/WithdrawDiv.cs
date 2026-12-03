/********************************************************************************
Copyright (C) Binod Nepal, Mix Open Foundation (http://mixof.org).

This file is part of MixERP.

MixERP is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

MixERP is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with MixERP.  If not, see <http://www.gnu.org/licenses/>.
***********************************************************************************/

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        /// <summary>
        ///     Text of the former reasonTextBox (multi-line, 5 rows, static id ReasonTextBox).
        /// </summary>
        private string reasonText;

        /// <summary>
        ///     True while the former ReasonTextBoxRequired RequiredFieldValidator has failed (Display=Dynamic: the
        ///     message is only rendered while invalid).
        /// </summary>
        private bool reasonRequiredFailed;

        private bool displayWithdrawDiv;

        private void AddWidthdrawDiv()
        {
            this.displayWithdrawDiv = this.DisplayWithdrawButton;
        }

        /// <summary>
        ///     RequiredFieldValidator semantics: the value is invalid when it is empty after trimming.
        /// </summary>
        private bool ValidateReason()
        {
            this.reasonRequiredFailed = string.IsNullOrWhiteSpace(this.reasonText);
            return !this.reasonRequiredFailed;
        }

        /// <summary>
        ///     The client-side validator re-validated on every change: clearing the field showed the message, filling
        ///     it hid the message.
        /// </summary>
        private void ReasonTextBox_Changed()
        {
            this.ValidateReason();
        }
    }
}
