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
        ///     Static client id of the hidden field TransactionChecklist.js fills with the e-mail template (the rendered
        ///     report). The field is deliberately not bound by Blazor: its value is written client-side.
        /// </summary>
        private const string EmailHiddenId = "EmailHidden";

        /// <summary>
        ///     Returns the client-side value of the EmailHidden field (formerly HiddenField.Value after the postback) as
        ///     UTF-8 bytes, so that .NET can read it as a stream (IJSStreamReference).
        /// </summary>
        private const string ReadEmailHiddenScript = "(function(){var e=document.getElementById('" + EmailHiddenId + "');return new TextEncoder().encode(e?e.value:'');})()";

        /// <summary>
        ///     Upper bound for the e-mail template read from the page: the 4 MB default request limit that bounded the
        ///     former form postback.
        /// </summary>
        private const long MaxEmailTemplateSize = 4L * 1024 * 1024;

        private bool displayEmailHidden;

        private void AddEmailHidden()
        {
            this.displayEmailHidden = true;
        }
    }
}
