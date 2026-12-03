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


namespace MixERP.Net.Core.Modules.BackOffice.Services.Models
{
    /// <summary>
    ///     Replaces <c>System.Web.UI.WebControls.ListItem</c> as the item type of <c>TaxData.asmx/GetSalesTaxes</c>.
    ///     It carries the JSON members the clients read (<c>bindAjaxData</c> uses <c>Text</c> and <c>Value</c>) with the
    ///     WebForms defaults <c>Selected = false</c> and <c>Enabled = true</c>. The WebForms <c>Attributes</c> member
    ///     (an <c>AttributeCollection</c>, never read by any caller) is not emitted.
    /// </summary>
    public sealed class ListItem
    {
        private string text;
        private string value;

        public ListItem()
        {
            this.Enabled = true;
        }

        public ListItem(string text, string value)
            : this()
        {
            this.text = text;
            this.value = value;
        }

        /// <summary>
        ///     As in WebForms, falls back to <see cref="Value" /> when no text was set.
        /// </summary>
        public string Text
        {
            get { return this.text ?? this.value ?? string.Empty; }
            set { this.text = value; }
        }

        /// <summary>
        ///     As in WebForms, falls back to <see cref="Text" /> when no value was set.
        /// </summary>
        public string Value
        {
            get { return this.value ?? this.text ?? string.Empty; }
            set { this.value = value; }
        }

        public bool Selected { get; set; }
        public bool Enabled { get; set; }
    }
}
