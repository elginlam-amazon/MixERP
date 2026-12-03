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

namespace MixERP.Net.Core.Modules.Sales.Services.Receipt
{
    /// <summary>
    ///     Replaces the WebForms <c>ListItem</c> (WebControls) as the item type returned by the Receipt script services
    ///     (Accounts.asmx, Currencies.asmx). It serializes with the same <c>Text</c>/<c>Value</c>/<c>Selected</c>/<c>Enabled</c>
    ///     property names, which <c>ajaxDataBind</c>/<c>bindAjaxData</c> read from <c>msg.d</c>.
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
        {
            this.text = text;
            this.value = value;
            this.Enabled = true;
        }

        //Same fallback as the WebForms ListItem: a missing text shows the value and vice versa.
        public string Text
        {
            get { return this.text ?? this.value ?? string.Empty; }
            set { this.text = value; }
        }

        public string Value
        {
            get { return this.value ?? this.text ?? string.Empty; }
            set { this.value = value; }
        }

        public bool Selected { get; set; }
        public bool Enabled { get; set; }
    }
}
