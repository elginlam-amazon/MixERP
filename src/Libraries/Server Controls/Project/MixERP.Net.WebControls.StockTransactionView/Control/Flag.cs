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
﻿
using System.Linq;
using System.Threading.Tasks;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.Flag;
using MixERP.Net.WebControls.StockTransactionViewFactory.Helpers;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        /// <summary>
        ///     Raised by the FlagControl (FlagPopUnder) Update button after its OnClientClick ("return getSelectedItems();")
        ///     returned true, which wrote the selection into SelectedValuesHidden. The FlagControl markup is rendered in
        ///     StockTransactionView.razor (formerly AddFlag).
        /// </summary>
        private async Task Flag_Updated(FlagUpdatedEventArgs e)
        {
            this.ClearErrorLabel();

            int flagTypeId = e.FlagId;

            string resource = this.DbTableName;
            string resourceKey = this.PrimaryKey;

            if (string.IsNullOrWhiteSpace(resource))
            {
                throw new MixERPException(Warnings.CannotCreateFlagTransactionTableNull);
            }

            if (string.IsNullOrWhiteSpace(resourceKey))
            {
                throw new MixERPException(Warnings.CannotCreateFlagTransactionTablePrimaryKeyNull);
            }

            await this.ReadSelectedValuesAsync().ConfigureAwait(true);

            Flags.CreateFlag(this.Catalog, this.UserId, flagTypeId, resource, resourceKey, this.GetSelectedValues().Select(t => Conversion.TryCastString(t)).ToList().ToCollection());

            this.LoadGridView();
        }
    }
}
