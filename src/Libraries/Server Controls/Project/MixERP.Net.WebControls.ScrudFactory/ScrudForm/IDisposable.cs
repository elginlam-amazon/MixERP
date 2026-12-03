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

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
                GC.SuppressFinalize(this);
            }
        }

        /// <summary>
        ///     Releases the render state in the original order: the container and panel models, the form rows (and
        ///     their IBrowserFile references), the grid, the required-field details literal, the buttons, the update
        ///     panel, the hidden fields, the message, the title and the description, the grid panel and the command
        ///     panels (unsubscribing their events), then the LocationChanged subscription.
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            if (this.scrudContainer)
            {
                this.scrudContainer = false;
            }

            if (this.formPanelCreated)
            {
                this.formPanelCreated = false;
                this.formPanelStyle = null;
            }

            if (this.formCreated)
            {
                this.formCreated = false;
            }

            if (this.formGridView != null)
            {
                this.formGridView.RowDataBound = null;
                this.formGridView.DataSource = null;
                this.formGridView = null;
                this.formGridViewSelectColumn = null;
            }

            if (this.requiredFieldDetailsLiteral != null)
            {
                this.requiredFieldDetailsLiteral = null;
            }

            if (this.formContainer != null)
            {
                this.ReleaseFormContainer();
                this.formContainer = null;
            }

            if (this.saveButtonCreated)
            {
                this.saveButtonCreated = false;
            }

            if (this.useButtonCreated)
            {
                this.useButtonCreated = false;
            }

            if (this.cancelButtonCreated)
            {
                this.cancelButtonCreated = false;
            }

            if (this.updatePanelCreated)
            {
                this.updatePanelCreated = false;
                this.asyncPostBackControls.Clear();
            }

            if (this.userIdHiddenValue != null)
            {
                this.userIdHiddenValue = null;
            }

            if (this.officeCodeHiddenValue != null)
            {
                this.officeCodeHiddenValue = null;
            }

            if (this.messageLabelCreated)
            {
                this.messageLabelCreated = false;
                this.ResetMessage();
            }

            if (this.titleLabelCreated)
            {
                this.titleLabelCreated = false;
                this.titleLabelText = null;
            }

            if (this.descriptionLabelCreated)
            {
                this.descriptionLabelCreated = false;
                this.descriptionLabelText = null;
            }

            if (this.gridPanelCreated)
            {
                this.gridPanelCreated = false;
                this.gridPanelAttributeStyle = null;
                this.lastValueHiddenCreated = false;
                this.pager = null;
            }

            //Top and bottom command panels: unsubscribe DeleteButtonClick / EditButtonClick and dispose.
            this.ReleaseCommandPanels();

            if (this.locationChangedSubscribed && this.Navigation != null)
            {
                this.Navigation.LocationChanged -= this.Navigation_LocationChanged;
                this.locationChangedSubscribed = false;
            }

            this.disposed = true;
        }
    }
}
