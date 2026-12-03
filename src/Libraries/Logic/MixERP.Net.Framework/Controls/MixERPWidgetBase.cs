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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace MixERP.Net.Framework.Controls
{
    /// <summary>
    ///     Base class of the dashboard widgets (Blazor components).
    ///     <para>
    ///         The WebForms dashboard called <c>widget.OnControlLoad(widget, new EventArgs())</c> right after
    ///         <c>Page.LoadControl(widgetSource)</c> + <c>placeholder.Controls.Add(widget)</c>. The Blazor dashboard
    ///         renders the widget through <c>DynamicComponent</c>, which offers no hook between activation and the first
    ///         render, so the widget invokes it itself: once per component instance, in <see cref="SetParametersAsync" />
    ///         (after the injected services and parameters are assigned, before <c>OnInitialized</c> and the first render).
    ///         Hosts must therefore NOT call <see cref="MixERPUserControlBase.OnControlLoad" /> again.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public abstract class MixERPWidget: MixERPUserControlBase, IWidget
    {
        private bool controlLoaded;

        public override AccessLevel AccessLevel
        {
            get { return AccessLevel.PolicyBased; }
        }

        public override Task SetParametersAsync(ParameterView parameters)
        {
            parameters.SetParameterProperties(this);

            if (!this.controlLoaded)
            {
                this.controlLoaded = true;
                this.OnControlLoad(this, new EventArgs());
            }

            //The parameters are already assigned.
            return base.SetParametersAsync(ParameterView.Empty);
        }
    }
}
