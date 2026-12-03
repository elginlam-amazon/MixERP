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

using MixERP.Net.Entities;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        /// <summary>Value of the PriceTypeTextBox filter input (markup in StockTransactionView.razor).</summary>
        private string priceTypeInputText;

        /// <summary>The price type field is not created for customer receipts.</summary>
        private bool PriceTypeFieldVisible
        {
            get { return this.SubBook != SubTranBook.Receipt; }
        }

        /// <summary>HtmlInputText.Value returned an empty string for an empty input.</summary>
        private string PriceTypeFilter
        {
            get { return this.priceTypeInputText ?? string.Empty; }
        }
    }
}
