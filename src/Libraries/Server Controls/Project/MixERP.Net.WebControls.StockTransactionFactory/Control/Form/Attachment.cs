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
using Microsoft.AspNetCore.Components;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Framework.Http;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.AttachmentFactory;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        /// <summary>
        ///     Catalog of the embedded Attachment component (the former new Attachment(AppUsers.GetCurrentUserDB())).
        ///     Captured during the HTTP request and carried into the interactive render.
        /// </summary>
        private string attachmentCatalog;

        private void CreateAttachmentPanel(ICollection<RenderFragment> container)
        {
            this.attachmentCatalog = this.GetAttachmentCatalog();

            container.Add(builder =>
            {
                builder.OpenElement(0, "h2");
                builder.AddAttribute(1, "id", "attachmentToggler");
                builder.AddContent(2, Titles.AttachmentsPlus);
                builder.CloseElement();

                builder.OpenElement(3, "div");
                builder.AddAttribute(4, "id", "attachment");
                builder.AddAttribute(5, "class", "ui segment initially hidden");

                builder.OpenComponent<Attachment>(6);
                builder.AddComponentParameter(7, nameof(Attachment.Catalog), this.attachmentCatalog);
                builder.AddComponentParameter(8, nameof(Attachment.ShowSaveButton), false);
                builder.CloseComponent();

                builder.CloseElement();
            });
        }

        private string GetAttachmentCatalog()
        {
            if (this.restoredState != null)
            {
                // Captured from the signed-in user during the prerender request.
                return this.restoredState.AttachmentCatalog;
            }

            if (HttpContextProvider.Current != null)
            {
                return AppUsers.GetCurrentUserDB();
            }

            // Interactive render without an HTTP request (e.g. navigation inside the circuit): the current
            // user's catalog is not reachable through AppUsers, which requires a request. The hosts supply the
            // same value as this form's Catalog (AppUsers.GetCurrentUserDB()), so use it.
            return this.Catalog;
        }
    }
}
