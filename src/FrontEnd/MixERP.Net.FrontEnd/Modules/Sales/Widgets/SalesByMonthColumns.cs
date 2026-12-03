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

using System.Collections.Generic;
using System.Linq;
using MixERP.Net.Entities.Transactions;

namespace MixERP.Net.Core.Modules.Sales.Widgets
{
    /// <summary>
    ///     The BoundField columns both sales-by-month widgets declared on their hidden GridView:
    ///     HeaderText OfficeCode/Jan..Dec bound to DataField office/jan..dec of <see cref="DbGetSalesByOfficesResult" />.
    /// </summary>
    internal static class SalesByMonthColumns
    {
        internal static readonly IList<string> Headers = new[]
        {
            "OfficeCode", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
        };

        internal static IList<string[]> GetRows(IEnumerable<DbGetSalesByOfficesResult> dataSource)
        {
            if (dataSource == null)
            {
                return null;
            }

            return dataSource.Select(item => new[]
            {
                HiddenGridViewTable.GetCellText(item.Office),
                HiddenGridViewTable.GetCellText(item.Jan),
                HiddenGridViewTable.GetCellText(item.Feb),
                HiddenGridViewTable.GetCellText(item.Mar),
                HiddenGridViewTable.GetCellText(item.Apr),
                HiddenGridViewTable.GetCellText(item.May),
                HiddenGridViewTable.GetCellText(item.Jun),
                HiddenGridViewTable.GetCellText(item.Jul),
                HiddenGridViewTable.GetCellText(item.Aug),
                HiddenGridViewTable.GetCellText(item.Sep),
                HiddenGridViewTable.GetCellText(item.Oct),
                HiddenGridViewTable.GetCellText(item.Nov),
                HiddenGridViewTable.GetCellText(item.Dec)
            }).ToList();
        }
    }
}
