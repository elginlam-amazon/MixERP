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

using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.WebControls.ScrudFactory.Controls;
using System.Collections.Generic;
using System.Globalization;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private CommandPanel bottomCommandPanel;
        private ScrudCommandPanelModel bottomCommandPanelModel;
        private CommandPanel topCommandPanel;
        private ScrudCommandPanelModel topCommandPanelModel;

        //Render state of the former messageLabel Label (see FormFactory/Alert.cs).
        private bool messageLabelCreated;
        private string messageLabelCssClass;
        private string messageLabelId;
        private string messageLabelStyle;
        private string messageLabelText;

        //The former officeCodeHidden / userIdHidden HiddenFields.
        private string officeCodeHiddenValue;
        private string userIdHiddenValue;

        //The former ScrudUpdatePanel UpdatePanel.
        private bool updatePanelCreated;

        /// <summary>
        ///     The version of the ScrudUpdatePanel region. ScrudForm.razor keys the region with it, so incrementing it
        ///     after a server event replaces the whole region content, exactly like the UpdatePanel partial update.
        ///     OnAfterRenderAsync then calls scrudInitialize() (formerly the ASP.NET AJAX end-request hook).
        /// </summary>
        private int updatePanelVersion;

        /// <summary>The ids of the controls that refreshed the update panel asynchronously (see AddScriptManager).</summary>
        private readonly List<string> asyncPostBackControls = new List<string>();

        /// <summary>
        ///     Formerly OnPreRender → AddScriptManager → ScriptManager.RegisterAsyncPostBackControl(...) for the save
        ///     button (registered twice in the original) and the top/bottom edit and delete buttons. Blazor interactive
        ///     events never reload the page, so there is nothing to register with a script manager. The list records the
        ///     same six asynchronous triggers; each of their handlers (and the Use/Cancel buttons, which were
        ///     ChildrenAsTriggers of the update panel) ends with <see cref="RefreshUpdatePanel" />, the partial update.
        /// </summary>
        private void AddScriptManager()
        {
            this.asyncPostBackControls.Clear();

            this.asyncPostBackControls.Add(SaveButtonId);
            this.asyncPostBackControls.Add(SaveButtonId);

            if (this.topCommandPanel != null && this.topCommandPanel.EditButton != null)
            {
                this.asyncPostBackControls.Add(this.topCommandPanel.EditButton.Id);
            }

            if (this.bottomCommandPanel != null && this.bottomCommandPanel.EditButton != null)
            {
                this.asyncPostBackControls.Add(this.bottomCommandPanel.EditButton.Id);
            }

            if (this.topCommandPanel != null && this.topCommandPanel.DeleteButton != null)
            {
                this.asyncPostBackControls.Add(this.topCommandPanel.DeleteButton.Id);
            }

            if (this.bottomCommandPanel != null && this.bottomCommandPanel.DeleteButton != null)
            {
                this.asyncPostBackControls.Add(this.bottomCommandPanel.DeleteButton.Id);
            }
        }

        /// <summary>
        ///     Creates the update panel content in the original order: the top command panel, the message label, the
        ///     grid panel, the form panel, the bottom command panel, then the UserIdHidden and OfficeCodeHidden fields.
        ///     The markup is rendered by ScrudForm.razor.
        /// </summary>
        private void AddUpdatePanel()
        {
            this.messageLabelCreated = true;
            this.ResetMessage();

            this.updatePanelCreated = true;

            this.topCommandPanelModel = this.topCommandPanel.GetCommandPanel("top");
            this.bottomCommandPanelModel = this.bottomCommandPanel.GetCommandPanel("bottom");

            //Bottom command panel.
            this.userIdHiddenValue = this.UserId.ToString(CultureInfo.InvariantCulture);
            this.officeCodeHiddenValue = this.OfficeCode;

            this.AddScriptManager();
        }

        private void CreateCommandPanels()
        {
            this.ReleaseCommandPanels();

            bool isModal = this.IsModal();

            this.bottomCommandPanel = new CommandPanel();
            this.bottomCommandPanel.DeleteButtonClick += this.DeleteButton_Click;
            this.bottomCommandPanel.EditButtonClick += this.EditButton_Click;
            this.bottomCommandPanel.IsModal = isModal;
            this.bottomCommandPanel.ButtonCssClass = this.GetCommandPanelButtonCssClass();
            this.bottomCommandPanel.CssClass = this.GetCommandPanelCssClass();
            this.bottomCommandPanel.SelectButtonIconCssClass = this.GetSelectButtonIconCssClass();
            this.bottomCommandPanel.CompactButtonIconCssClass = this.GetCompactButtonIconCssClass();
            this.bottomCommandPanel.AllButtonIconCssClass = this.GetAllButtonIconCssClass();
            this.bottomCommandPanel.AddButtonIconCssClass = this.GetAddButtonIconCssClass();
            this.bottomCommandPanel.EditButtonIconCssClass = this.GetEditButtonIconCssClass();
            this.bottomCommandPanel.DeleteButtonIconCssClass = this.GetDeleteButtonIconCssClass();
            this.bottomCommandPanel.PrintButtonIconCssClass = this.GetPrintButtonIconCssClass();

            this.topCommandPanel = new CommandPanel();
            this.topCommandPanel.DeleteButtonClick += this.DeleteButton_Click;
            this.topCommandPanel.EditButtonClick += this.EditButton_Click;
            this.topCommandPanel.IsModal = isModal;
            this.topCommandPanel.ButtonCssClass = this.GetCommandPanelButtonCssClass();
            this.topCommandPanel.CssClass = this.GetCommandPanelCssClass();
            this.topCommandPanel.SelectButtonIconCssClass = this.GetSelectButtonIconCssClass();
            this.topCommandPanel.CompactButtonIconCssClass = this.GetCompactButtonIconCssClass();
            this.topCommandPanel.AllButtonIconCssClass = this.GetAllButtonIconCssClass();
            this.topCommandPanel.AddButtonIconCssClass = this.GetAddButtonIconCssClass();
            this.topCommandPanel.EditButtonIconCssClass = this.GetEditButtonIconCssClass();
            this.topCommandPanel.DeleteButtonIconCssClass = this.GetDeleteButtonIconCssClass();
            this.topCommandPanel.PrintButtonIconCssClass = this.GetPrintButtonIconCssClass();
        }

        /// <summary>Unsubscribes and disposes the command panels (re-initialization and Dispose).</summary>
        private void ReleaseCommandPanels()
        {
            if (this.topCommandPanel != null)
            {
                this.topCommandPanel.DeleteButtonClick -= this.DeleteButton_Click;
                this.topCommandPanel.EditButtonClick -= this.EditButton_Click;
                this.topCommandPanel.Dispose();
                this.topCommandPanel = null;
            }

            if (this.bottomCommandPanel != null)
            {
                this.bottomCommandPanel.DeleteButtonClick -= this.DeleteButton_Click;
                this.bottomCommandPanel.EditButtonClick -= this.EditButton_Click;
                this.bottomCommandPanel.Dispose();
                this.bottomCommandPanel = null;
            }

            this.topCommandPanelModel = null;
            this.bottomCommandPanelModel = null;
        }

        private string GetItemSelectorPath()
        {
            string itemSelectorPath = this.ItemSelectorPath;

            if (string.IsNullOrWhiteSpace(itemSelectorPath))
            {
                itemSelectorPath = DbConfig.GetScrudParameter(this.Catalog, "ItemSelectorPath");
            }

            if (string.IsNullOrWhiteSpace(itemSelectorPath))
            {
                return itemSelectorPath;
            }

            //The HtmlAnchor resolved its app-relative HRef ("~/General/ItemSelector.aspx", the DB default) when it
            //rendered; the href attribute is now written as is, so the path is resolved here.
            string resolved = PageUtility.ResolveUrl(itemSelectorPath);

            if ((resolved == "~" || resolved.StartsWith("~/", System.StringComparison.Ordinal)) && this.Navigation != null)
            {
                //Interactive rendering without a configured path base: resolve against the app base URI.
                string basePath = new System.Uri(this.Navigation.BaseUri).AbsolutePath;
                resolved = basePath.TrimEnd('/') + (resolved.Length == 1 ? "/" : resolved.Substring(1));
            }

            return resolved;
        }

        private string GetResourceClassName()
        {
            string resourceClassName = this.ResourceClassName;

            if (string.IsNullOrWhiteSpace(resourceClassName))
            {
                resourceClassName = DbConfig.GetScrudParameter(this.Catalog, "ResourceClassName");
            }

            return resourceClassName;
        }

        /// <summary>
        ///     The partial update after a server event: increments the region version so ScrudForm.razor replaces the
        ///     region content, and requests a render. OnAfterRenderAsync calls scrudInitialize() for the new content.
        /// </summary>
        private void RefreshUpdatePanel()
        {
            this.updatePanelVersion++;
            this.StateHasChanged();
        }
    }
}
