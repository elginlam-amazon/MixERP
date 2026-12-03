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
using Microsoft.AspNetCore.Components.Rendering;
using MixERP.Net.Common.Models;

namespace MixERP.Net.Common.Helpers
{
    public static class GridViewHelper
    {
        public static void AddDataBoundControl(ICollection<GridColumn> grid, string dataField, string headerText, string dataFormatString = "", bool alignRight = false)
        {
            if (grid == null)
            {
                return;
            }

            GridColumn field = new GridColumn();
            field.DataField = dataField;
            field.HeaderText = headerText;
            field.DataFormatString = dataFormatString;

            if (alignRight)
            {
                field.HeaderCssClass = "text right";
                field.ItemCssClass = "text right";
            }

            grid.Add(field);
        }

        /// <summary>
        ///     Row-select template: a Semantic UI toggle checkbox (replaces the WebForms ITemplate).
        /// </summary>
        [CLSCompliant(false)]
        public class GridViewSelectTemplate
        {
            public RenderFragment Template
            {
                get { return BuildTemplate; }
            }

            public static implicit operator RenderFragment(GridViewSelectTemplate template)
            {
                return template == null ? null : template.Template;
            }

            public RenderFragment ToRenderFragment()
            {
                return this.Template;
            }

            private static void BuildTemplate(RenderTreeBuilder builder)
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "class", "ui toggle checkbox");

                builder.OpenElement(2, "input");
                builder.AddAttribute(3, "type", "checkbox");
                builder.CloseElement();

                builder.OpenElement(4, "label");
                builder.CloseElement();

                builder.CloseElement();
            }
        }
    }
}
