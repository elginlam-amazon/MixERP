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
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using System;
using System.Globalization;

namespace MixERP.Net.FrontEnd
{
    public partial class MixERPMaster : MixERPMasterPage
    {
        protected string CatalogLiteral { get; private set; }
        protected string BranchNameLiteral { get; private set; }
        protected string SignOutLiteral { get; private set; }
        protected string UserGreetingLiteral { get; private set; }
        protected string ChangePasswordLiteral { get; private set; }
        protected string ManageProfileLiteral { get; private set; }
        protected string MixERPDocumentationLiteral { get; private set; }
        protected string NotificationLiteral { get; private set; }
        protected string VersionLiteral { get; private set; }

        /// <summary>
        ///     The ContentMenuLiteral of the original master (never assigned there either: it renders empty).
        /// </summary>
        protected string ContentMenuLiteral { get; set; }

        protected MarkupString TerminateScript { get; private set; }

        protected override void OnInitialized()
        {
            // MixERPMasterPage.OnLoad (RegisterJavascript) ran before the master's Page_Load.
            base.OnInitialized();
            this.Page_Load(this, EventArgs.Empty);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            this.CatalogLiteral = AppUsers.GetCurrentUserDB();
            this.BranchNameLiteral = AppUsers.GetCurrent().View.OfficeName;
            this.SignOutLiteral = Titles.SignOut;
            this.UserGreetingLiteral = String.Format(CultureInfo.CurrentCulture, Labels.UserGreeting,
                AppUsers.GetCurrent().View.UserName);
            this.ChangePasswordLiteral = Titles.ChangePassword;
            this.ManageProfileLiteral = Titles.ManageProfile;
            this.MixERPDocumentationLiteral = Titles.MixERPDocumentation;
            this.NotificationLiteral = Titles.Notifications;
            this.VersionLiteral = GetProductVersion();
            this.TerminateScript = MasterPageMarkup.GetMixERPMasterTerminateScript();
        }

        public static string GetProductVersion()
        {
            return ProductVersion.Get();
        }
    }
}
