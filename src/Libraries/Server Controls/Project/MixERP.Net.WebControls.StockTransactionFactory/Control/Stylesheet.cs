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

using MixERP.Net.Common;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        /// <summary>
        ///     The stylesheet is a static web asset of this Razor class library (wwwroot/css), served by the host at
        ///     _content/MixERP.Net.WebControls.StockTransactionFactory/css/StockTransactionFactory.css (replaces the
        ///     embedded WebResource).
        /// </summary>
        private const string resource = "css/StockTransactionFactory.css";

        /// <summary>
        ///     Href of the &lt;link rel="stylesheet"&gt; rendered into the page head through &lt;HeadContent&gt;
        ///     (the former Page.Header.Controls.Add(HtmlLink)).
        /// </summary>
        private string stylesheetHref;

        private void AddStylesheet()
        {
            string href = PageUtility.ResolveUrl("~/_content/MixERP.Net.WebControls.StockTransactionFactory/" + resource);

            if (href.StartsWith("~", System.StringComparison.Ordinal))
            {
                // No request (interactive circuit) and no configured path base: root-relative URL.
                href = href.Substring(1);
            }

            this.stylesheetHref = href;
        }
    }
}
