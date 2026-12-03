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

namespace MixERP.Net.Framework.Controls
{
    /// <summary>
    ///     Base class for MixERP user controls (Blazor components).
    ///     <see cref="OnControlLoad" /> is not invoked automatically; derived host bases call it explicitly.
    /// </summary>
    [CLSCompliant(false)]
    public abstract class MixERPUserControlBase : ComponentBase, IControl, IDisposable
    {
        private bool disposed;

        public abstract AccessLevel AccessLevel { get; }

        [Parameter]
        public ValidateRequestMode ValidDateRequest { get; set; } = ValidateRequestMode.Inherit;

        [Parameter]
        public string MasterPageId { get; set; }

        [Parameter]
        public bool RemoveTheme { get; set; }

        [Parameter]
        public string OverridePath { get; set; }

        public abstract void OnControlLoad(object sender, EventArgs e);

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            this.disposed = true;
        }

        protected bool IsDisposed
        {
            get { return this.disposed; }
        }
    }
}