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
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace MixERP.Net.Framework.Controls
{
    /// <summary>
    ///     Base class for MixERP pages (Blazor components).
    ///     The legacy page used a no-op page state persister, so view state was never persisted;
    ///     Blazor components have no view state, so that behaviour is inherent here.
    /// </summary>
    [CLSCompliant(false)]
    public class MixERPWebPageBase : ComponentBase, IDisposable
    {
        private readonly PlaceHolderRegistry pagePlaceHolders = new PlaceHolderRegistry();
        private readonly HashSet<string> masterPlaceHolderIds = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        ///     Placeholder registry supplied by the layout (the master page equivalent) as a cascading value.
        /// </summary>
        [CascadingParameter]
        public PlaceHolderRegistry MasterPlaceHolders { get; set; }

        /// <summary>
        ///     Placeholder registry for containers declared in this page's own markup
        ///     (<c>&lt;MixERPPlaceHolder Id="..." Registry="@PagePlaceHolders" /&gt;</c>).
        /// </summary>
        public PlaceHolderRegistry PagePlaceHolders
        {
            get { return this.pagePlaceHolders; }
        }

        /// <summary>
        ///     Adds the content to the Master Pages' (layout's) Content Place Holder.
        /// </summary>
        /// <param name="placeHolderId"></param>
        /// <param name="content"></param>
        public void AddToMasterPage(string placeHolderId, RenderFragment content)
        {
            var master = this.MasterPlaceHolders;

            if (master != null)
            {
                if (content != null)
                {
                    master.Add(placeHolderId, content);

                    if (!string.IsNullOrWhiteSpace(placeHolderId))
                    {
                        this.masterPlaceHolderIds.Add(placeHolderId);
                    }
                }
            }
        }

        public void AddToPage(string namingContainerId, RenderFragment content)
        {
            if (content != null)
            {
                this.pagePlaceHolders.Add(namingContainerId, content);
            }
        }

        /// <summary>
        ///     Content added to the master page lived for one request in WebForms; remove what this
        ///     page added to the layout's placeholders when the page goes away.
        /// </summary>
        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            var master = this.MasterPlaceHolders;

            if (master != null)
            {
                foreach (string id in this.masterPlaceHolderIds)
                {
                    master.Clear(id);
                }
            }

            this.masterPlaceHolderIds.Clear();
        }
    }
}