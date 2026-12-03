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
using MixERP.Net.Framework.Controls;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Static metadata of a module control that the WebForms <c>/Modules/{*path}</c> host (Modules/Default.aspx) read
    ///     from the loaded control: <c>OverridePath</c>, <c>IsLandingPage</c>, <c>RemoveTheme</c> and
    ///     <c>ValidDateRequest</c> (values the <c>.ascx</c> constructor assigned). The Blazor host reads them from the type
    ///     (no instantiation), e.g.
    ///     <c>[ModuleControl(OverridePath = "/Modules/Sales/Delivery.mix", IsLandingPage = false)]</c>.
    ///     Only meaningful for components hosted through <c>ModuleRegistry.Map(...)</c>; routable module components set
    ///     the same values on themselves.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class ModuleControlAttribute : Attribute
    {
        public ModuleControlAttribute()
        {
            this.ValidateRequest = ValidateRequestMode.Inherit;
        }

        /// <summary>
        ///     The page path the hosting page uses for menu/policy matching (MixERPWebpage.OverridePath).
        /// </summary>
        public string OverridePath { get; set; }

        /// <summary>
        ///     MixERPWebpage.IsLandingPage of the hosting page.
        /// </summary>
        public bool IsLandingPage { get; set; }

        /// <summary>
        ///     <c>Page.Theme = null</c> (no-op: the WebForms host had themes disabled).
        /// </summary>
        public bool RemoveTheme { get; set; }

        /// <summary>
        ///     <c>Page.ValidateRequestMode</c> of the hosting page (no request validation exists in Blazor; kept as data).
        /// </summary>
        public ValidateRequestMode ValidateRequest { get; set; }
    }
}
