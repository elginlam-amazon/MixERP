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
using Microsoft.AspNetCore.Components.Rendering;

namespace MixERP.Net.WebControls.ScrudFactory.Helpers
{
    /// <summary>
    /// Formerly a WebForms template for the UpdateProgress control. Produces the same
    /// div &gt; img markup as a RenderFragment. Unused, as in the original.
    /// </summary>
    internal sealed class AjaxProgressTemplate
    {
        private readonly string cssClass;
        private readonly string spinnerImageCssClass;
        private readonly string spinnerImagePath;

        public AjaxProgressTemplate(string cssClass, string spinnerImageCssClass, string spinnerImagePath)
        {
            this.cssClass = cssClass;
            this.spinnerImageCssClass = spinnerImageCssClass;
            this.spinnerImagePath = spinnerImagePath;
        }

        public RenderFragment InstantiateIn()
        {
            return (RenderTreeBuilder builder) =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "class", this.cssClass);

                builder.OpenElement(2, "img");
                builder.AddAttribute(3, "src", this.spinnerImagePath);
                builder.AddAttribute(4, "class", this.spinnerImageCssClass);
                builder.CloseElement();

                builder.CloseElement();
            };
        }
    }
}