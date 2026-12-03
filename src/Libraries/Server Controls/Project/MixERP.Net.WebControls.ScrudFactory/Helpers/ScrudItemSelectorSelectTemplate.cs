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
using System.Data;
using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Components;
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.ScrudFactory.Helpers
{
    /// <summary>
    ///     The "Select" cell of the item selector grid (formerly a WebForms template). Each data row renders
    ///     <c>&lt;a href="#" class="{ItemSelectorSelectAnchorCssClass}" onclick="sisUpdateValue('{first column}');"&gt;Select&lt;/a&gt;</c>.
    /// </summary>
    internal sealed class ScrudItemSelectorSelectTemplate : IDisposable
    {
        public string Catalog { get; set; }

        public ScrudItemSelectorSelectTemplate(string catalog)
        {
            this.Catalog = catalog;
        }

        /// <summary>
        ///     Replaces InstantiateIn + BindData. The outer function runs once per bound row (InstantiateIn and the
        ///     anchor's DataBinding), the returned fragment renders the anchor.
        /// </summary>
        public RenderFragment<object> GetCellTemplate()
        {
            return dataItem =>
            {
                // InstantiateIn: href "#", class from the scrud configuration, inner text "Select".
                string cssClass = DbConfig.GetScrudParameter(this.Catalog, "ItemSelectorSelectAnchorCssClass");
                string text = Titles.Select;

                // BindData: onclick only when the data item is a DataRowView (MixERPGrid binds a DataTable through
                // its DefaultView, so every data row is a DataRowView).
                string onclick = null;
                DataRowView rowView = dataItem as DataRowView;
                if (rowView != null)
                {
                    string value = Convert.ToString(rowView[0], CultureInfo.CurrentCulture);
                    onclick = "sisUpdateValue('" + JavaScriptEncoder.Default.Encode(value ?? string.Empty) + "');";
                }

                return builder =>
                {
                    builder.OpenElement(0, "a");
                    builder.AddAttribute(1, "href", "#");
                    builder.AddAttribute(2, "class", cssClass ?? string.Empty);

                    if (onclick != null)
                    {
                        builder.AddAttribute(3, "onclick", onclick);
                    }

                    builder.AddContent(4, text);
                    builder.CloseElement();
                };
            };
        }

        #region IDisposable

        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
            }
        }

        private void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            this.disposed = true;
        }

        #endregion
    }
}
