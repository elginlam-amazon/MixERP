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
using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm
    {
        private const string TRAN_ID_PARAMETER_NAME = "TranId";

        /// <summary>
        ///     Formerly Page.Request["TranId"]; the value comes from the query string of the current location.
        /// </summary>
        private string GetTranId()
        {
            string value = null;

            if (this.Navigation != null)
            {
                Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(new Uri(this.Navigation.Uri).Query);

                if (query.TryGetValue(TRAN_ID_PARAMETER_NAME, out StringValues tranId))
                {
                    value = tranId.ToString();
                }
            }

            long transactionMasterId = Conversion.TryCastLong(value);
            return transactionMasterId.ToString(CultureInfo.InvariantCulture);
        }
    }
}
