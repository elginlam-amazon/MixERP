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

namespace MixERP.Net.WebControls.Common.ScriptServices
{
    /// <summary>
    ///     Text/value pair returned by the script services to fill drop-down lists.
    ///     Replaces System.Web.UI.WebControls.ListItem, which the services serialized to JSON
    ///     (the client scripts read the Text and Value members).
    /// </summary>
    public sealed class ListItem
    {
        public ListItem()
        {
        }

        public ListItem(string text)
            : this(text, text)
        {
        }

        public ListItem(string text, string value)
        {
            this.Text = text;
            this.Value = value;
            this.Enabled = true;
        }

        public string Text { get; set; }
        public string Value { get; set; }
        public bool Selected { get; set; }
        public bool Enabled { get; set; }
    }
}
