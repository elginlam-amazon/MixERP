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

namespace MixERP.Net.Core.Modules.Finance.Services.Models
{
    /// <summary>
    ///     Wire replacement for the WebForms <c>ListItem</c> (WebControls) returned by the Finance script services.
    ///     JavaScriptSerializer serialized the public properties <c>Text</c>, <c>Value</c>, <c>Selected</c> and
    ///     <c>Enabled</c> (PascalCase), which the client reads through <c>bindAjaxData(msg.d, ...)</c>
    ///     (<c>Text</c>/<c>Value</c>). The same shape is produced here.
    /// </summary>
    public sealed class ListItem
    {
        public ListItem()
        {
            this.Enabled = true;
        }

        public ListItem(string text, string value)
        {
            this.text = text;
            this.value = value;
            this.Selected = false;
            this.Enabled = true;
        }

        private string text;
        private string value;

        /// <summary>
        ///     As the WebForms ListItem: falls back to <see cref="Value" /> when no text was set.
        /// </summary>
        public string Text
        {
            get { return this.text ?? this.value ?? string.Empty; }
            set { this.text = value; }
        }

        /// <summary>
        ///     As the WebForms ListItem: falls back to <see cref="Text" /> when no value was set.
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
