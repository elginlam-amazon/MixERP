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

using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.i18n.Resources;
using MixERP.Net.TransactionGovernor.Verification;
using MixERP.Net.WebControls.TransactionChecklist.Helpers;

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        /// <summary>
        ///     Formerly a LinkButton postback (CausesValidation=false). The e-mail template is written into the
        ///     EmailHidden field by TransactionChecklist.js (prepareEmail), so it is read from the browser.
        /// </summary>
        private async Task EmailLinkButton_Click()
        {
            string tranId = this.GetTranId();

            string emailTemplate = await this.ReadEmailHiddenAsync().ConfigureAwait(true);

            if (string.IsNullOrWhiteSpace(tranId))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(emailTemplate))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(this.PartyEmailAddress))
            {
                return;
            }

            EmailHelper email = new EmailHelper(this.Catalog, emailTemplate, this.Text + " #" + tranId, this.PartyEmailAddress);
            email.SendEmail();
            this.subTitleText = string.Format(CultureInfo.CurrentCulture, Labels.EmailSentConfirmation, WebUtility.HtmlEncode(this.PartyEmailAddress));

            // The postback reloaded the page, which re-ran the checklist script (hide the withdraw panel, prepare the
            // e-mail template again).
            await this.ReinitializeClientScriptAsync().ConfigureAwait(true);
        }

        /// <summary>
        ///     Formerly a Button postback with CausesValidation=true: the reason RequiredFieldValidator is evaluated
        ///     first and blocks the withdrawal when it fails.
        /// </summary>
        private async Task OkButton_Click()
        {
            if (!this.ValidateReason())
            {
                return;
            }

            if (this.RestrictedTransactionMode)
            {
                this.messageText = Labels.CannotWithdrawTransaction;
                this.messageCssClass = "ui block message red vpad12";
                await this.ReinitializeClientScriptAsync().ConfigureAwait(true);
                return;
            }

            string tranId = this.GetTranId();

            if (string.IsNullOrWhiteSpace(tranId))
            {
                await this.ReinitializeClientScriptAsync().ConfigureAwait(true);
                return;
            }

            if (this.IsNonGlTransaction)
            {
                this.messageText = Labels.CannotWithdrawNotValidGLTransaction;
                this.messageCssClass = "ui block message red vpad12";
                await this.ReinitializeClientScriptAsync().ConfigureAwait(true);
                return;
            }

            DateTime transactionDate = DateTime.Now;
            long transactionMasterId = Conversion.TryCastLong(tranId);

            Entities.Models.Transactions.Verification model = VerificationStatus.GetVerificationStatus(this.Catalog, transactionMasterId, this.IsStockTransferRequest);
            if (
                model.VerificationStatusId.Equals(0) //Awaiting verification
                ||
                model.VerificationStatusId.Equals(1) //Automatically Approved by Workflow
                )
            {
                //Withdraw this transaction.
                if (transactionMasterId > 0)
                {
                    if (Withdrawal.WithdrawTransaction(this.Catalog, this.IsStockTransferRequest, transactionMasterId, this.UserId, this.reasonText))
                    {
                        this.messageText = string.Format(CultureInfo.CurrentCulture, Labels.TransactionWithdrawnMessage, transactionDate.ToShortDateString());
                        this.messageCssClass = "ui block message yellow vpad12";
                    }
                }
            }
            else
            {
                this.messageText = Labels.CannotWithdrawTransaction;
                this.messageCssClass = "ui block message red vpad12";
            }

            this.ShowVerificationStatus(tranId);

            await this.ReinitializeClientScriptAsync().ConfigureAwait(true);
        }

        /// <summary>
        ///     Re-runs the checklist script after a former postback handler, as the page reload used to do.
        /// </summary>
        private async Task ReinitializeClientScriptAsync()
        {
            try
            {
                await this.JS.InvokeVoidAsync("eval", ReinitializeScript).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone; nothing to re-bind.
            }
            catch (JSException ex)
            {
                // A client-side script error only broke the script in WebForms, never the server-side page.
                this.Logger.LogWarning(ex, "The transaction checklist script failed to initialize.");
            }
            catch (TaskCanceledException ex)
            {
                this.Logger.LogWarning(ex, "Initializing the transaction checklist script timed out.");
            }
        }

        /// <summary>
        ///     Reads the client-side value of EmailHidden (the whole rendered report HTML, formerly posted back with
        ///     the form). It is transferred as a JS stream, in chunks, because it usually exceeds the SignalR
        ///     message size limit. Returns an empty string when it cannot be read, which the guards treat like an
        ///     empty template.
        /// </summary>
        private async Task<string> ReadEmailHiddenAsync()
        {
            try
            {
                IJSStreamReference reference = await this.JS.InvokeAsync<IJSStreamReference>("eval", ReadEmailHiddenScript).ConfigureAwait(true);

                await using (reference.ConfigureAwait(true))
                {
                    Stream stream = await reference.OpenReadStreamAsync(MaxEmailTemplateSize).ConfigureAwait(true);

                    await using (stream.ConfigureAwait(true))
                    {
                        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                        {
                            return await reader.ReadToEndAsync().ConfigureAwait(true);
                        }
                    }
                }
            }
            catch (JSDisconnectedException)
            {
                return string.Empty;
            }
            catch (JSException ex)
            {
                this.Logger.LogWarning(ex, "Could not read the e-mail template from the page.");
                return string.Empty;
            }
            catch (TaskCanceledException ex)
            {
                this.Logger.LogWarning(ex, "Reading the e-mail template from the page timed out.");
                return string.Empty;
            }
        }
    }
}
