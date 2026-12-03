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

using MixERP.Net.ApplicationState;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        /// <summary>The DateFromDateTextBox (markup in StockTransactionView.razor), used for validation.</summary>
        private DateTextBox dateFromDateTextBox;

        /// <summary>The date text, two-way bound to the date text box.</summary>
        private string dateFromText;

        /// <summary>
        ///     The original DateTextBox (Mode = FrequencyType.FiscalYearStartDate) initialized its text from the office's
        ///     frequency dates when OfficeId was assigned.
        /// </summary>
        private void InitializeDateFrom(FrequencyDates dates)
        {
            this.dateFromText = dates.FiscalYearStartDate.ToShortDateString();
        }
    }
}
