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
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MixERP.Net.Common;
using MixERP.Net.Entities;
using MixERP.Net.Entities.Helpers;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.StockTransactionViewFactory.Data.Helpers;
using MixERP.Net.WebControls.StockTransactionViewFactory.Helpers;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        /// <summary>
        ///     Instantiates the Actions and Select template columns of a data row (TemplateField.ItemTemplate).
        ///     The action template instance is kept per row so RowDataBound can set its anchors (FindControl).
        /// </summary>
        private void ProductViewGridView_RowCreated(MixERPGridRowEventArgs e)
        {
            if (e == null || e.Row.RowType != MixERPGridRowType.DataRow)
            {
                return;
            }

            int rowIndex = e.Row.RowIndex;

            GridViewColumnHelper.StockTransactionViewActionTemplate actionTemplate = new GridViewColumnHelper.StockTransactionViewActionTemplate();
            this.actionTemplates[rowIndex] = actionTemplate;
            e.Row.Cells[0].Template = actionTemplate.InstantiateIn(rowIndex);

            GridViewColumnHelper.StockTransactionViewSelectTemplate selectTemplate = new GridViewColumnHelper.StockTransactionViewSelectTemplate();
            this.selectTemplates[rowIndex] = selectTemplate;
            e.Row.Cells[1].Template = selectTemplate.InstantiateIn(rowIndex);
        }

        private void ProductViewGridView_RowDataBound(MixERPGridRowEventArgs e)
        {
            if (e == null)
            {
                return;
            }
            if (e.Row.RowType == MixERPGridRowType.DataRow)
            {
                string id = e.Row.Cells[2].Text;
                if (!string.IsNullOrWhiteSpace(id))
                {
                    GridViewColumnHelper.StockTransactionViewActionTemplate actionTemplate;
                    this.actionTemplates.TryGetValue(e.Row.RowIndex, out actionTemplate);

                    if (!string.IsNullOrWhiteSpace(this.PreviewUrl))
                    {
                        string popUpQuotationPreviewUrl = this.ResolveUrl(this.PreviewUrl + "?TranId=" + id);

                        if (actionTemplate != null)
                        {
                            actionTemplate.PrintAnchorOnClick = "showWindow('" + popUpQuotationPreviewUrl + "');return false;";
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(this.ChecklistUrl))
                    {
                        if (actionTemplate != null)
                        {
                            string checkListUrl = this.ResolveUrl(this.ChecklistUrl + "?TranId=" + id);
                            actionTemplate.ChecklistAnchorHref = checkListUrl;
                        }
                    }
                }
            }
        }

        private void LoadGridView()
        {
            DateTime dateFrom = Conversion.TryCastDate(this.dateFromText);
            DateTime dateTo = Conversion.TryCastDate(this.dateToText);
            string office = this.OfficeFilter;
            string party = this.PartyFilter;
            string priceType = string.Empty;
            string user = this.UserFilter;
            string referenceNumber = this.ReferenceNumberFilter;
            string statementReference = this.StatementReferenceFilter;
            string bookName = TransactionBookHelper.GetInvariantTransactionBookName(this.Book, this.SubBook);

            if (this.PriceTypeFieldVisible)
            {
                priceType = this.PriceTypeFilter;
            }

            int userId = this.UserId;
            int officeId = this.OfficeId;

            // A new column list and data source make MixERPGridView re-bind (the equivalent of DataBind()).
            List<MixERPGridColumn> columns = new List<MixERPGridColumn>();
            GridViewColumnHelper.AddColumns(columns, this.SubBook);

            IEnumerable dataSource;

            if (this.IsNonGlTransaction)
            {
                dataSource = NonGlStockTransaction.GetView(this.Catalog, userId, bookName, officeId, dateFrom,
                    dateTo, office, party, priceType, user, referenceNumber, statementReference).ToList();
            }
            else if (this.Book == TranBook.Sales && this.SubBook == SubTranBook.Receipt)
            {
                dataSource = CustomerReceipts.GetView(this.Catalog, userId, officeId, dateFrom, dateTo,
                    office, party, user, referenceNumber, statementReference).ToList();
            }
            else
            {
                dataSource = GLStockTransaction.GetView(this.Catalog, userId, bookName, officeId, dateFrom,
                    dateTo, office, party, priceType, user, referenceNumber, statementReference).ToList();
            }

            this.DataBind(columns, dataSource);
        }

        private void DataBind(IList<MixERPGridColumn> columns, object dataSource)
        {
            this.ReleaseRowTemplates();
            this.gridColumns = columns;
            this.gridDataSource = dataSource;

            // Fresh grid DOM for every bind, so the client script binds the new rows exactly once.
            this.gridLoadCounter++;
            this.gridRebound = true;
        }
    }
}
