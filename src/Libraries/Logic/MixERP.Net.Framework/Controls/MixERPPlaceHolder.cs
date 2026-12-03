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
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MixERP.Net.Framework.Controls
{
    /// <summary>
    ///     Renders the content registered for <see cref="Id" /> in a <see cref="PlaceHolderRegistry" />.
    ///     The registry is taken from the <see cref="Registry" /> parameter, or else from a cascading value
    ///     (e.g. supplied by the layout, which plays the role of the master page).
    /// </summary>
    [CLSCompliant(false)]
    public sealed class MixERPPlaceHolder : ComponentBase, IDisposable
    {
        private PlaceHolderRegistry subscribed;

        [Parameter]
        public string Id { get; set; }

        [Parameter]
        public PlaceHolderRegistry Registry { get; set; }

        [CascadingParameter]
        public PlaceHolderRegistry CascadedRegistry { get; set; }

        private PlaceHolderRegistry Effective
        {
            get { return this.Registry ?? this.CascadedRegistry; }
        }

        protected override void OnParametersSet()
        {
            var effective = this.Effective;

            if (!ReferenceEquals(effective, this.subscribed))
            {
                if (this.subscribed != null)
                {
                    this.subscribed.Changed -= this.OnRegistryChanged;
                }

                this.subscribed = effective;

                if (this.subscribed != null)
                {
                    this.subscribed.Changed += this.OnRegistryChanged;
                }
            }
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            var registry = this.Effective;

            if (registry == null)
            {
                return;
            }

            foreach (var fragment in registry.Get(this.Id))
            {
                builder.OpenRegion(0);
                builder.AddContent(1, fragment);
                builder.CloseRegion();
            }
        }

        private void OnRegistryChanged(object sender, string placeHolderId)
        {
            if (string.Equals(placeHolderId, this.Id, StringComparison.Ordinal))
            {
                _ = this.InvokeAsync(this.StateHasChanged);
            }
        }

        public void Dispose()
        {
            if (this.subscribed != null)
            {
                this.subscribed.Changed -= this.OnRegistryChanged;
                this.subscribed = null;
            }
        }
    }
}