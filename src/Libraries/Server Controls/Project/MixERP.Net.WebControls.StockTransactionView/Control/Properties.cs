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
using Microsoft.AspNetCore.Components;
using MixERP.Net.Entities;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        [Parameter]
        public string AddNewUrl { get; set; }

        [Parameter]
        public string Catalog { get; set; }

        [Parameter]
        public TranBook Book { get; set; }

        [Parameter]
        public string ChecklistUrl { get; set; }

        [Parameter]
        public string PreviewUrl { get; set; }

        [Parameter]
        public bool ShowMergeToDeliveryButton { get; set; }

        [Parameter]
        public string MergeToDeliveryButtonUrl { get; set; }

        [Parameter]
        public bool ShowMergeToGRNButton { get; set; }

        [Parameter]
        public string MergeToGRNButtonUrl { get; set; }

        [Parameter]
        public bool ShowMergeToOrderButton { get; set; }

        [Parameter]
        public string MergeToOrderButtonUrl { get; set; }

        [Parameter]
        public SubTranBook SubBook { get; set; }

        [Parameter]
        public string Text { get; set; }

        [Parameter]
        public string DbTableName { get; set; }

        [Parameter]
        public string PrimaryKey { get; set; }

        [Parameter]
        public bool IsNonGlTransaction { get; set; }

        [Parameter]
        public bool ShowReturnButton { get; set; }

        [Parameter]
        public string ReturnButtonUrl { get; set; }

        [Parameter]
        public int UserId { get; set; }

        [Parameter]
        public int OfficeId { get; set; }
    }
}
