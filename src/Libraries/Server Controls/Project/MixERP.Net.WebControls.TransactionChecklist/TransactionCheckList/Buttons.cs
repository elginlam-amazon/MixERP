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
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        // URLs of the checklist anchors. A null value means the anchor is not rendered (its guard failed).
        private string attachmentUrl;
        private string customerReportUrl;
        private string glAdviceUrl;
        private string addNewUrl;
        private string receiptUrl;
        private string viewUrl;
        private string reportUrl;

        private bool displayEmailReportLinkButton;
        private bool displayWithdrawAnchor;

        /// <summary>
        ///     Menu width in pixels, formatted invariantly for the style attribute.
        /// </summary>
        private string widthText;

        private void AddAttachmentAnchor()
        {
            this.attachmentUrl = null;

            if (this.DisplayAttachmentButton)
            {
                if (this.GetTranId().Equals("0"))
                {
                    return;
                }

                if (string.IsNullOrWhiteSpace(this.AttachmentBookName))
                {
                    return;
                }

                string overridePath = this.OverridePath;

                if (string.IsNullOrWhiteSpace(overridePath))
                {
                    overridePath = PageUtility.GetCurrentPageUrl(this.Navigation);
                }

                string url = string.Format(CultureInfo.InvariantCulture, "~/Modules/BackOffice/AttachmentManager.mix?OverridePath={0}&Book={1}&Id={2}", overridePath, this.AttachmentBookName, this.GetTranId());

                // HtmlAnchor.HRef resolved "~/" at render time.
                this.attachmentUrl = this.ResolveUrl(url);
            }
        }

        /// <summary>
        ///     Ports AddButtons: the vertical menu (width from GetWidth) holding the panel header and the panel body.
        /// </summary>
        private void AddButtons()
        {
            this.widthText = this.GetWidth().ToString(CultureInfo.InvariantCulture);
            this.AddPanelBody();
        }

        private void AddCustomerReportAnchor()
        {
            this.customerReportUrl = null;

            if (this.DisplayCustomerReportButton)
            {
                if (string.IsNullOrWhiteSpace(this.CustomerReportPath))
                {
                    return;
                }

                if (this.GetTranId().Equals("0"))
                {
                    return;
                }

                this.customerReportUrl = this.ResolveUrl(this.CustomerReportPath + "?" + TRAN_ID_PARAMETER_NAME + "=" + this.GetTranId());
            }
        }

        private void AddEmailReportLinkButton()
        {
            this.displayEmailReportLinkButton = false;

            if (this.DisplayEmailReportButton)
            {
                if (string.IsNullOrWhiteSpace(this.PartyEmailAddress))
                {
                    return;
                }

                this.displayEmailReportLinkButton = true;
            }
        }

        private void AddNewAnchor()
        {
            this.addNewUrl = null;

            if (string.IsNullOrWhiteSpace(this.AddNewPath))
            {
                return;
            }

            this.addNewUrl = this.ResolveUrl(this.AddNewPath);
        }

        /// <summary>
        ///     Rendered order (see the .razor): Withdraw, ViewReport, EmailReport, CustomerReport, PrintReceipt,
        ///     PrintGL, Attachment, AddNew, View, Back.
        /// </summary>
        private void AddPanelBody()
        {
            this.AddWidthdrawAnchor();
            this.AddViewReportAnchor();
            this.AddEmailReportLinkButton();
            this.AddCustomerReportAnchor();
            this.AddPrintReceiptAnchor();
            this.AddPrintGLAnchor();
            this.AddAttachmentAnchor();
            this.AddNewAnchor();
            this.AddViewAnchor();
        }

        private void AddPrintGLAnchor()
        {
            this.glAdviceUrl = null;

            if (this.DisplayPrintGlEntryButton)
            {
                if (string.IsNullOrWhiteSpace(this.GlAdvicePath))
                {
                    return;
                }

                if (this.GetTranId().Equals("0"))
                {
                    return;
                }

                this.glAdviceUrl = this.ResolveUrl(this.GlAdvicePath + "?" + TRAN_ID_PARAMETER_NAME + "=" + this.GetTranId());
            }
        }

        private void AddPrintReceiptAnchor()
        {
            this.receiptUrl = null;

            if (this.DisplayPrintReceiptButton)
            {
                if (string.IsNullOrWhiteSpace(this.ReceiptAdvicePath))
                {
                    return;
                }

                if (this.GetTranId().Equals("0"))
                {
                    return;
                }

                this.receiptUrl = this.ResolveUrl(this.ReceiptAdvicePath + "?" + TRAN_ID_PARAMETER_NAME + "=" + this.GetTranId());
            }
        }

        private void AddViewAnchor()
        {
            this.viewUrl = null;

            if (string.IsNullOrWhiteSpace(this.ViewPath))
            {
                return;
            }

            this.viewUrl = this.ResolveUrl(this.ViewPath);
        }

        private void AddViewReportAnchor()
        {
            this.reportUrl = null;

            if (this.DisplayViewReportButton)
            {
                if (string.IsNullOrWhiteSpace(this.ReportPath))
                {
                    return;
                }

                if (this.GetTranId().Equals("0"))
                {
                    return;
                }

                this.reportUrl = this.ResolveUrl(this.ReportPath + "?" + TRAN_ID_PARAMETER_NAME + "=" + this.GetTranId());
            }
        }

        private void AddWidthdrawAnchor()
        {
            this.displayWithdrawAnchor = this.DisplayWithdrawButton;
        }

        /// <summary>
        ///     Resolves an application-relative URL ("~/x") the way Control.ResolveUrl / HtmlAnchor.HRef did. During
        ///     interactive rendering there is no HttpContext (and no path base) to resolve against, so the application
        ///     base path comes from the NavigationManager, which is available in both prerendering and interactive
        ///     rendering. Any other URL is returned unchanged.
        /// </summary>
        private string ResolveUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return string.Empty;
            }

            bool appRelative = url.Equals("~", StringComparison.Ordinal) || url.StartsWith("~/", StringComparison.Ordinal);

            if (this.Navigation == null || !appRelative)
            {
                return PageUtility.ResolveUrl(url);
            }

            string basePath = new Uri(this.Navigation.BaseUri).AbsolutePath.TrimEnd('/');
            string relative = url.Substring(1).TrimStart('/');

            return basePath + "/" + relative;
        }

        private static string GetShowWindowScript(string url)
        {
            return "showWindow('" + url + "');";
        }

        private double GetWidth()
        {
            if (this.Width > 0)
            {
                return this.Width;
            }

            return 400; //Todo: Can be parameterized on a config file.
        }
    }
}
