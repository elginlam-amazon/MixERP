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
        ///     Text (rendered raw, as a Label did) and CSS class of the former messageLabel.
        /// </summary>
        private string messageText;

        private string messageCssClass;

        /// <summary>
        ///     The message label starts empty; the withdraw handler fills it and the value persists between clicks
        ///     (formerly through ViewState).
        /// </summary>
        private void AddMessageLabel()
        {
            this.messageText = string.Empty;
            this.messageCssClass = null;
        }
    }
}
