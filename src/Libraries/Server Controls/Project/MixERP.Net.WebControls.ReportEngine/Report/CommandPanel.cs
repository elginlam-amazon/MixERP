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

using System.Collections.Generic;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.ReportEngine
{
    public partial class Report
    {
        private string GetImageButtonCssClass()
        {
            string cssClass = this.ImageButtonCssClass;

            if (string.IsNullOrWhiteSpace(cssClass))
            {
                cssClass = ConfigurationHelper.GetReportParameter("ImageButtonCssClass");
            }

            return cssClass;
        }

        /// <summary>
        ///     Ports AddCommandPanel: the "ReportParameterPanel" panel (class "report-command hide") with its six image
        ///     buttons in the original order. Report.razor renders each button as &lt;input type="image"&gt;.
        /// </summary>
        private void AddCommandPanel()
        {
            this.commandPanel = new List<CommandButton>();

            this.AddEmailImageButton(this.commandPanel);
            this.AddPrintImageButton(this.commandPanel);
            this.AddGoTopImageButton(this.commandPanel);
            this.AddGoBottomImageButton(this.commandPanel);
            this.AddFilterImageButton(this.commandPanel);
            this.AddCloseImageButton(this.commandPanel);
        }

        private void AddEmailImageButton(List<CommandButton> p)
        {
            // The e-mail button had no client script and no server-side click handler (its postback only re-rendered
            // the page), so it renders without onclick.
            this.emailImageButton = new CommandButton
            {
                ID = "SendEmailImageButton",
                CssClass = this.GetImageButtonCssClass(),
                ImageUrl = PageUtility.ResolveUrl(ConfigurationHelper.GetReportParameter("EmailIcon")),
                ToolTip = Titles.Email
            };

            p.Add(this.emailImageButton);
        }

        private void AddPrintImageButton(List<CommandButton> p)
        {
            this.printImageButton = new CommandButton
            {
                ID = "PrintImageButton",
                CssClass = this.GetImageButtonCssClass(),
                OnClientClick = "javascript:window.print();return false;",
                ImageUrl = PageUtility.ResolveUrl(ConfigurationHelper.GetReportParameter("PrintIcon")),
                ToolTip = Titles.Print
            };

            p.Add(this.printImageButton);
        }

        private void AddGoTopImageButton(List<CommandButton> p)
        {
            this.goTopImageButton = new CommandButton
            {
                ID = "GoTop",
                CssClass = this.GetImageButtonCssClass(),
                OnClientClick = "window.scrollTo(0, 0);",
                ImageUrl = PageUtility.ResolveUrl(ConfigurationHelper.GetReportParameter("GoTopIcon")),
                ToolTip = Titles.GoToTop
            };

            p.Add(this.goTopImageButton);
        }

        private void AddGoBottomImageButton(List<CommandButton> p)
        {
            this.goBottomImageButton = new CommandButton
            {
                CssClass = this.GetImageButtonCssClass(),
                ID = "GoBottom",
                OnClientClick = "window.scrollTo(0,document.body.scrollHeight);",
                ImageUrl = PageUtility.ResolveUrl(ConfigurationHelper.GetReportParameter("GoBottomIcon")),
                ToolTip = Titles.GoToBottom
            };

            p.Add(this.goBottomImageButton);
        }

        private void AddFilterImageButton(List<CommandButton> p)
        {
            this.filterImageButton = new CommandButton
            {
                ID = "FilterImageButton",
                CssClass = this.GetImageButtonCssClass(),
                OnClientClick = "$('.report-parameter').toggle(500);return false;",
                ImageUrl = PageUtility.ResolveUrl(ConfigurationHelper.GetReportParameter("FilterIcon")),
                ToolTip = Titles.Filter
            };

            p.Add(this.filterImageButton);
        }

        private void AddCloseImageButton(List<CommandButton> p)
        {
            this.closeImageButton = new CommandButton
            {
                CssClass = this.GetImageButtonCssClass(),
                ID = "CloseImageButton",
                OnClientClick = "closeWindow();",
                ImageUrl = PageUtility.ResolveUrl(ConfigurationHelper.GetReportParameter("CloseIcon")),
                ToolTip = Titles.Close
            };

            p.Add(this.closeImageButton);
        }

        /// <summary>
        ///     An image button of the command panel (formerly an ImageButton child control).
        /// </summary>
        private sealed class CommandButton
        {
            public string ID { get; set; }
            public string CssClass { get; set; }
            public string ImageUrl { get; set; }
            public string ToolTip { get; set; }
            public string OnClientClick { get; set; }
        }
    }
}
