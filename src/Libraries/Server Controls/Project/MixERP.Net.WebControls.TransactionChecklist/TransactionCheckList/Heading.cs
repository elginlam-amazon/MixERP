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

using Microsoft.AspNetCore.Components;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        /// <summary>
        ///     Text of the former subTitleLiteral (rendered raw, as a Literal did).
        /// </summary>
        private string subTitleText;

        /// <summary>
        ///     Text of the former titleLiteral (rendered raw, as a Literal did).
        /// </summary>
        private string titleText;

        /// <summary>
        ///     Text and CSS class of the former verificationLabel (rendered raw inside a span, as a Label did).
        /// </summary>
        private string verificationText;

        private string verificationCssClass;

        /// <summary>
        ///     The former AddBreak: a line break after the verification label.
        /// </summary>
        private static readonly RenderFragment AddBreak = builder =>
        {
            builder.OpenElement(0, "br");
            builder.CloseElement();
        };

        /// <summary>
        ///     The former AddRuler: a Semantic UI divider.
        /// </summary>
        private static readonly RenderFragment AddRuler = builder =>
        {
            builder.OpenElement(0, "hr");
            builder.AddAttribute(1, "class", "ui divider");
            builder.CloseElement();
        };

        /// <summary>
        ///     Ports AddHeader. Markup order (rendered by the .razor): title, ruler, subtitle, ruler, verification
        ///     label, break.
        /// </summary>
        private void AddHeader()
        {
            this.AddTitle();
            this.AddVerificationLabel();
        }

        /// <summary>
        ///     Initial subtitle. Assigned once; the e-mail confirmation replaces it and persists afterwards.
        /// </summary>
        private void AddSubtitle()
        {
            this.subTitleText = Labels.TransactionPostedSuccessfully;
        }

        private void AddTitle()
        {
            this.titleText = this.Text;
        }

        private void AddVerificationLabel()
        {
            // A new, empty Label was created on every request before the status was applied.
            this.verificationText = null;
            this.verificationCssClass = null;
            this.ShowVerificationStatus(this.GetTranId());
        }

        private static MarkupString Raw(string html)
        {
            return new MarkupString(html ?? string.Empty);
        }
    }
}
