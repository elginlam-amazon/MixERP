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

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Static metadata of a module control: the master page of the former <c>.ascx</c> (its <c>MasterPageId</c>,
    ///     assigned in the WebForms constructor), e.g. <c>[MasterPage("~/MixERPReportMaster.Master")]</c>. The
    ///     <c>/Modules/{*path}</c> host reads it from the component type — the control is never instantiated to read it
    ///     (an instance created outside the renderer has no injected services and would be disposed unrendered).
    ///     <para>
    ///         Precedence in the host: the component's own <c>@layout</c> → the master page id given to
    ///         <c>ModuleRegistry.Map(path, type, masterPageId)</c> → this attribute → <c>BackendMaster</c>.
    ///     </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class MasterPageAttribute : Attribute
    {
        public MasterPageAttribute(string masterPageId)
        {
            this.MasterPageId = masterPageId;
        }

        /// <summary>
        ///     The legacy master page path (<c>~/MixERPReportMaster.Master</c>, <c>MixERPBlankMaster.Master</c>, ...).
        /// </summary>
        public string MasterPageId { get; private set; }
    }
}
