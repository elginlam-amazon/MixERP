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

using System.Globalization;
using System.Net;
using MixERP.Net.Common;
using MixERP.Net.i18n;
using MixERP.Net.i18n.Resources;
using MixERP.Net.TransactionGovernor.Verification;

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        /// <summary>
        ///     Sets the verification label text and CSS class. The resource templates are rendered raw (as the Label
        ///     did); the user-supplied values inserted into them (verifier name, verification reason) are HTML-encoded
        ///     so that a reason typed by a user cannot inject markup.
        /// </summary>
        private void ShowVerificationStatus(string tranId)
        {
            if (this.HideVerificationMessage)
            {
                return;
            }

            if (this.IsNonGlTransaction)
            {
                return;
            }

            long transactionMasterId = Conversion.TryCastLong(tranId);

            if (transactionMasterId <= 0)
            {
                return;
            }

            Entities.Models.Transactions.Verification model = VerificationStatus.GetVerificationStatus(this.Catalog, transactionMasterId, this.IsStockTransferRequest);

            string verifierName = WebUtility.HtmlEncode(model.VerifierName);
            string verificationReason = WebUtility.HtmlEncode(model.VerificationReason);

            switch (model.VerificationStatusId)
            {
                case -3:
                    this.verificationCssClass = "ui block message red";
                    this.verificationText = string.Format(CultureInfo.CurrentCulture, Labels.TransactionRejectedDetails, verifierName, model.VerifiedDate.ToString(CurrentCulture.GetCurrentUICulture()), verificationReason);
                    break;
                case -2:
                    this.verificationCssClass = "ui block message yellow";
                    this.verificationText = string.Format(CultureInfo.CurrentCulture, Labels.TransactionClosedDetails, verifierName, model.VerifiedDate.ToString(CurrentCulture.GetCurrentUICulture()), verificationReason);
                    break;
                case -1:
                    this.verificationText = string.Format(CultureInfo.CurrentCulture, Labels.TransactionWithdrawnDetails, verifierName, model.VerifiedDate.ToString(CurrentCulture.GetCurrentUICulture()), verificationReason);
                    this.verificationCssClass = "ui block message yellow";
                    break;
                case 0:
                    this.verificationText = Labels.TransactionAwaitingVerification;
                    this.verificationCssClass = "ui block message blue";
                    break;
                case 1:
                    this.verificationText = string.Format(CultureInfo.CurrentCulture, Labels.TransactionAutoApprovedDetails, verifierName, model.VerifiedDate.ToString(CurrentCulture.GetCurrentUICulture()));
                    this.verificationCssClass = "ui block message green";
                    break;
                case 2:
                    this.verificationText = string.Format(CultureInfo.CurrentCulture, Labels.TransactionApprovedDetails, verifierName, model.VerifiedDate.ToString(CurrentCulture.GetCurrentUICulture()));
                    this.verificationCssClass = "ui block message green";
                    break;
            }
        }
    }
}
