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
    ///     Maps a widget component to its legacy user-control path as stored in <c>core.widgets.widget_source</c>
    ///     (e.g. <c>[WidgetSource("/Modules/Sales/Widgets/SalesByOfficeWidget.ascx")]</c>). The dashboard resolves the
    ///     database value through <see cref="WidgetRegistry" /> instead of <c>Page.LoadControl</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
    public sealed class WidgetSourceAttribute : Attribute
    {
        public WidgetSourceAttribute(string legacyPath)
        {
            this.LegacyPath = legacyPath;
        }

        /// <summary>
        ///     The legacy virtual path of the widget (<c>~/</c> or <c>/</c> prefixed; compared case-insensitively).
        /// </summary>
        public string LegacyPath { get; private set; }
    }
}
