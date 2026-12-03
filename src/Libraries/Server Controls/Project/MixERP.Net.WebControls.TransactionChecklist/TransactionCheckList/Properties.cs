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

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        [Parameter]
        public string AddNewPath { get; set; }

        [Parameter]
        public string AttachmentBookName { get; set; }

        [Parameter]
        public string Catalog { get; set; }

        [Parameter]
        public string CustomerReportButtonText { get; set; }

        [Parameter]
        public string CustomerReportPath { get; set; }

        [Parameter]
        public bool HideVerificationMessage { get; set; }

        [Parameter]
        public bool DisplayAttachmentButton { get; set; }

        [Parameter]
        public bool DisplayCustomerReportButton { get; set; }

        [Parameter]
        public bool DisplayEmailReportButton { get; set; }

        [Parameter]
        public bool DisplayPrintGlEntryButton { get; set; }

        [Parameter]
        public bool DisplayPrintReceiptButton { get; set; }

        [Parameter]
        public bool DisplayViewReportButton { get; set; }

        [Parameter]
        public bool DisplayWithdrawButton { get; set; }

        [Parameter]
        public string EmailReportButtonText { get; set; }

        [Parameter]
        public string GlAdvicePath { get; set; }

        [Parameter]
        public bool IsNonGlTransaction { get; set; }

        [Parameter]
        public bool IsStockTransferRequest { get; set; }

        [Parameter]
        public string TableName { get; set; }

        [Parameter]
        public string OverridePath { get; set; }

        [Parameter]
        public string PartyEmailAddress { get; set; }

        [Parameter]
        public string ReceiptAdvicePath { get; set; }

        [Parameter]
        public string ReportPath { get; set; }

        [Parameter]
        public string Text { get; set; }

        [Parameter]
        public string ViewPath { get; set; }

        [Parameter]
        public string ViewReportButtonText { get; set; }

        /// <summary>
        ///     Width of the checklist menu and withdraw panel, in pixels (formerly a WebControl Unit, read as its pixel
        ///     value). 0 or less means the default of 400px.
        /// </summary>
        [Parameter]
        public double Width { get; set; }

        [Parameter]
        public int UserId { get; set; }

        [Parameter]
        public bool RestrictedTransactionMode { get; set; }
    }
}
