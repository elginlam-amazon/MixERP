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

using MixERP.Net.i18n.Resources;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MixERP.Net.WebControls.ScrudFactory.Controls
{
    /// <summary>The kind of element a <see cref="ScrudCommandButtonModel" /> renders.</summary>
    internal enum ScrudCommandButtonKind
    {
        /// <summary>
        ///     An HtmlButton: <c>&lt;button class type="button" title onclick&gt;innerHtml&lt;/button&gt;</c>.
        /// </summary>
        InputButton,

        /// <summary>
        ///     A hidden postback Button: <c>&lt;input type="submit" name id value title class="hidden" [role]&gt;</c>,
        ///     handled by the ScrudForm component.
        /// </summary>
        HiddenEditButton,

        /// <summary>See <see cref="HiddenEditButton" />.</summary>
        HiddenDeleteButton
    }

    /// <summary>A button of the command panel (formerly an HtmlButton or a WebForms Button child control).</summary>
    internal sealed class ScrudCommandButtonModel
    {
        public ScrudCommandButtonKind Kind { get; set; }

        /// <summary>The id and the name of a hidden postback button (e.g. EditButtontop).</summary>
        public string Id { get; set; }

        public string CssClass { get; set; }
        public string Title { get; set; }

        /// <summary>The inline onclick attribute of an InputButton.</summary>
        public string OnClick { get; set; }

        /// <summary>
        ///     The former Button.OnClientClick of a hidden postback button (<c>return(scrudConfirmAction());</c>).
        ///     It is not rendered inline: the ScrudForm handler runs it through JS interop first and only
        ///     performs the server action when it returns true (the "return" semantics of the original).
        /// </summary>
        public string OnClientClick { get; set; }

        /// <summary>The value attribute of a hidden postback button.</summary>
        public string Value { get; set; }

        /// <summary>The inner HTML of an InputButton.</summary>
        public string InnerHtml { get; set; }

        /// <summary>The role attribute (role="edit" on the hidden edit button).</summary>
        public string Role { get; set; }

        /// <summary>Button.CausesValidation of a hidden postback button.</summary>
        public bool CausesValidation { get; set; }
    }

    /// <summary>The command panel (formerly an HtmlGenericControl div with role="toolbar").</summary>
    internal sealed class ScrudCommandPanelModel
    {
        public ScrudCommandPanelModel()
        {
            this.Role = "toolbar";
            this.Buttons = new List<ScrudCommandButtonModel>();
        }

        public string Role { get; private set; }
        public string CssClass { get; set; }
        public string ControlSuffix { get; set; }
        public IList<ScrudCommandButtonModel> Buttons { get; private set; }
    }

    internal sealed class CommandPanel : IDisposable
    {
        private ScrudCommandPanelModel commandPanel;

        /// <summary>Raised by <see cref="RaiseDeleteButtonClick" /> (formerly the DeleteButton postback Click).</summary>
        public event Func<object, EventArgs, Task> DeleteButtonClick;

        /// <summary>Raised by <see cref="RaiseEditButtonClick" /> (formerly the EditButton postback Click).</summary>
        public event Func<object, EventArgs, Task> EditButtonClick;

        public string AddButtonIconCssClass { get; set; }
        public string AllButtonIconCssClass { get; set; }
        public string ButtonCssClass { get; set; }
        public string CompactButtonIconCssClass { get; set; }
        public string CssClass { get; set; }
        public ScrudCommandButtonModel DeleteButton { get; private set; }
        public string DeleteButtonIconCssClass { get; set; }
        public ScrudCommandButtonModel EditButton { get; private set; }
        public string EditButtonIconCssClass { get; set; }
        public string PrintButtonIconCssClass { get; set; }
        public string SelectButtonIconCssClass { get; set; }

        /// <summary>
        ///     True when the page was opened as a modal (<c>modal=1</c> query string). Formerly IsModal() read
        ///     the current HTTP handler (Page); it is now set by the ScrudForm component from NavigationManager.
        /// </summary>
        public bool IsModal { get; set; }

        public ScrudCommandPanelModel GetCommandPanel(string controlSuffix)
        {
            this.commandPanel = new ScrudCommandPanelModel();
            this.commandPanel.CssClass = this.CssClass;
            this.commandPanel.ControlSuffix = controlSuffix;

            this.AddSelectButton(this.commandPanel);
            this.AddShowCompactButton(this.commandPanel);
            this.AddShowAllButton(this.commandPanel);
            this.AddAddButton(this.commandPanel);
            this.AddEditButtonHidden(this.commandPanel, controlSuffix);
            this.AddEditButtonVisible(this.commandPanel, controlSuffix);
            this.AddDeleteButtonHidden(this.commandPanel, controlSuffix);
            this.AddDeleteButtonVisible(this.commandPanel, controlSuffix);
            this.AddPrintButton(this.commandPanel);

            return this.commandPanel;
        }

        private void AddAddButton(ScrudCommandPanelModel p)
        {
            ScrudCommandButtonModel addButton = this.GetInputButton("CTRL + SHIFT + A", "return(scrudAddNew());", Titles.AddNew, this.ButtonCssClass, this.AddButtonIconCssClass);
            p.Buttons.Add(addButton);
        }

        private void AddDeleteButtonHidden(ScrudCommandPanelModel p, string controlSuffix)
        {
            this.DeleteButton = this.GetButton("CTRL + SHIFT + D", "return(scrudConfirmAction());", Titles.DeleteSelected);
            this.DeleteButton.Kind = ScrudCommandButtonKind.HiddenDeleteButton;
            this.DeleteButton.Id = "DeleteButton" + controlSuffix;
            this.DeleteButton.CssClass = "hidden";
            this.DeleteButton.CausesValidation = false;
            p.Buttons.Add(this.DeleteButton);
        }

        private void AddDeleteButtonVisible(ScrudCommandPanelModel p, string controlSuffix)
        {
            ScrudCommandButtonModel deleteButton = this.GetInputButton("CTRL + SHIFT + D", "$('#DeleteButton" + controlSuffix + "').click();return false;", Titles.DeleteSelected, this.ButtonCssClass, this.DeleteButtonIconCssClass);
            p.Buttons.Add(deleteButton);
        }

        private void AddEditButtonHidden(ScrudCommandPanelModel p, string controlSuffix)
        {
            this.EditButton = this.GetButton("CTRL + SHIFT + E", "return(scrudConfirmAction());", Titles.EditSelected);
            this.EditButton.Kind = ScrudCommandButtonKind.HiddenEditButton;
            this.EditButton.Role = "edit";
            this.EditButton.Id = "EditButton" + controlSuffix;
            this.EditButton.CssClass = "hidden";
            p.Buttons.Add(this.EditButton);
        }

        private void AddEditButtonVisible(ScrudCommandPanelModel p, string controlSuffix)
        {
            ScrudCommandButtonModel editButton = this.GetInputButton("CTRL + SHIFT + E", "$('#EditButton" + controlSuffix + "').click();return false;", Titles.EditSelected, this.ButtonCssClass, this.EditButtonIconCssClass);
            p.Buttons.Add(editButton);
        }

        private void AddPrintButton(ScrudCommandPanelModel p)
        {
            ScrudCommandButtonModel printButton = this.GetInputButton("CTRL + SHIFT + P", "scrudPrintGridView();", Titles.Print, this.ButtonCssClass, this.PrintButtonIconCssClass);
            p.Buttons.Add(printButton);
        }

        private void AddSelectButton(ScrudCommandPanelModel p)
        {
            if (this.IsModal)
            {
                ScrudCommandButtonModel addSelectButton = this.GetInputButton("RETURN", "scrudSelectAndClose();", Titles.Select, this.ButtonCssClass, this.SelectButtonIconCssClass);
                p.Buttons.Add(addSelectButton);
            }
        }

        private void AddShowAllButton(ScrudCommandPanelModel p)
        {
            ScrudCommandButtonModel showAllButton = this.GetInputButton("CTRL + SHIFT + S", "scrudShowAll();", Titles.ShowAll, this.ButtonCssClass, this.AllButtonIconCssClass);
            p.Buttons.Add(showAllButton);
        }

        private void AddShowCompactButton(ScrudCommandPanelModel p)
        {
            ScrudCommandButtonModel showCompactButton = this.GetInputButton("CTRL + SHIFT + C", "scrudShowCompact();", Titles.ShowCompact, this.ButtonCssClass, this.CompactButtonIconCssClass);
            p.Buttons.Add(showCompactButton);
        }

        private ScrudCommandButtonModel GetButton(string toolTip, string onClientClick, string text)
        {
            ScrudCommandButtonModel button = new ScrudCommandButtonModel
            {
                CssClass = this.ButtonCssClass,
                Title = toolTip,
                OnClientClick = onClientClick,
                Value = text,
                CausesValidation = true
            };

            return button;
        }

        private ScrudCommandButtonModel GetInputButton(string title, string onclick, string value, string cssClass, string iconCssClass)
        {
            ScrudCommandButtonModel inputButton = new ScrudCommandButtonModel
            {
                Kind = ScrudCommandButtonKind.InputButton,
                CssClass = cssClass,
                Title = title,
                OnClick = onclick
            };

            if (!string.IsNullOrWhiteSpace(iconCssClass))
            {
                inputButton.InnerHtml = @"<i class='" + iconCssClass + "'></i> " + value;
            }
            else
            {
                inputButton.InnerHtml = value;
            }

            return inputButton;
        }

        /// <summary>Formerly OnDeleteButtonClick, the Click handler of the hidden DeleteButton.</summary>
        internal async Task RaiseDeleteButtonClick(EventArgs e)
        {
            Func<object, EventArgs, Task> handler = this.DeleteButtonClick;

            if (handler != null)
            {
                await handler(this, e).ConfigureAwait(true);
            }
        }

        /// <summary>Formerly OnEditButtonClick, the Click handler of the hidden EditButton.</summary>
        internal async Task RaiseEditButtonClick(EventArgs e)
        {
            Func<object, EventArgs, Task> handler = this.EditButtonClick;

            if (handler != null)
            {
                await handler(this, e).ConfigureAwait(true);
            }
        }

        #region IDisposable

        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
            }
        }

        private void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            if (this.commandPanel != null)
            {
                this.commandPanel.Buttons.Clear();
                this.commandPanel = null;
            }

            if (this.EditButton != null)
            {
                this.EditButtonClick = null;
                this.EditButton = null;
            }

            if (this.DeleteButton != null)
            {
                this.DeleteButtonClick = null;
                this.DeleteButton = null;
            }

            this.disposed = true;
        }

        #endregion
    }
}
