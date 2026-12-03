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

using Microsoft.AspNetCore.Components;
using MixERP.Net.Common.Models;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudItemSelector
    {
        /// <summary>
        ///     The control ID (formerly the inherited Control.ID set by the host page). It is captured but not rendered,
        ///     exactly as before: the container panel never rendered an id.
        /// </summary>
        [Parameter]
        public string ID { get; set; }

        [Parameter]
        public string ButtonCssClass { get; set; }

        [Parameter]
        public string Catalog { get; set; }

        [Parameter]
        public Unit ButtonHeight { get; set; }

        [Parameter]
        public Unit ButtonWidth { get; set; }

        [Parameter]
        public string FilterDropDownListCssClass { get; set; }

        [Parameter]
        public string FilterTextBoxCssClass { get; set; }

        [Parameter]
        public string GridPanelCssClass { get; set; }

        [Parameter]
        public Unit GridPanelHeight { get; set; }

        /// <summary>Note: as in the original control, a positive value sets the grid panel HEIGHT (kept verbatim).</summary>
        [Parameter]
        public Unit GridPanelWidth { get; set; }

        [Parameter]
        public string GridViewAlternateRowCssClass { get; set; }

        [Parameter]
        public string GridViewCssClass { get; set; }

        /// <summary>Accepted for compatibility; it had no effect before either (the search grid has no pager).</summary>
        [Parameter]
        public string GridViewPagerCssClass { get; set; }

        [Parameter]
        public string GridViewRowCssClass { get; set; }

        [Parameter]
        public string ResourceClassName { get; set; }

        [Parameter]
        public string TopPanelCssClass { get; set; }

        /// <summary>Accepted for compatibility; it had no effect before either (the top panel renders no table).</summary>
        [Parameter]
        public string TopPanelTableCssClass { get; set; }
    }
}
