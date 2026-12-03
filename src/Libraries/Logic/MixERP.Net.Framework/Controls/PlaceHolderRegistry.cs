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
    ///     Holds content fragments keyed by placeholder id. Replaces adding controls to
    ///     WebForms ContentPlaceHolder / naming containers. Content is rendered by
    ///     <see cref="MixERPPlaceHolder" /> components with a matching <c>Id</c>; content added
    ///     for an id that has no placeholder on the page is simply never rendered.
    /// </summary>
    [CLSCompliant(false)]
    public sealed class PlaceHolderRegistry
    {
        private readonly Dictionary<string, List<RenderFragment>> items =
            new Dictionary<string, List<RenderFragment>>(StringComparer.Ordinal);

        private readonly object syncRoot = new object();

        public event EventHandler<string> Changed;

        public void Add(string placeHolderId, RenderFragment content)
        {
            if (string.IsNullOrWhiteSpace(placeHolderId) || content == null)
            {
                return;
            }

            lock (this.syncRoot)
            {
                List<RenderFragment> list;

                if (!this.items.TryGetValue(placeHolderId, out list))
                {
                    list = new List<RenderFragment>();
                    this.items.Add(placeHolderId, list);
                }

                list.Add(content);
            }

            this.Changed?.Invoke(this, placeHolderId);
        }

        public IReadOnlyList<RenderFragment> Get(string placeHolderId)
        {
            if (string.IsNullOrWhiteSpace(placeHolderId))
            {
                return Array.Empty<RenderFragment>();
            }

            lock (this.syncRoot)
            {
                List<RenderFragment> list;
                return this.items.TryGetValue(placeHolderId, out list)
                    ? list.ToArray()
                    : Array.Empty<RenderFragment>();
            }
        }

        public void Clear(string placeHolderId)
        {
            if (string.IsNullOrWhiteSpace(placeHolderId))
            {
                return;
            }

            bool removed;

            lock (this.syncRoot)
            {
                removed = this.items.Remove(placeHolderId);
            }

            if (removed)
            {
                this.Changed?.Invoke(this, placeHolderId);
            }
        }
    }
}