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
using MixERP.Net.Common.Helpers;
using MixERP.Net.Common.Models;
using MixERP.Net.Entities;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.Common;
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MixERP.Net.WebControls.StockTransactionViewFactory.Helpers
{
    public static class GridViewColumnHelper
    {
        public static void AddColumns(IList<MixERPGridColumn> grid, SubTranBook book)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            grid.Clear();

            AddTemplateFields(grid);

            List<GridColumn> boundFields = new List<GridColumn>();

            GridViewHelper.AddDataBoundControl(boundFields, "Id", Titles.Id);
            GridViewHelper.AddDataBoundControl(boundFields, "ValueDate", Titles.ValueDate, "{0:d}");
            GridViewHelper.AddDataBoundControl(boundFields, "Office", Titles.Office);
            GridViewHelper.AddDataBoundControl(boundFields, "ReferenceNumber", Titles.ReferenceNumber);
            GridViewHelper.AddDataBoundControl(boundFields, "Party", Titles.Party);

            if (book != SubTranBook.Receipt)
            {
                GridViewHelper.AddDataBoundControl(boundFields, "PriceType", Titles.PriceType);
            }

            GridViewHelper.AddDataBoundControl(boundFields, "Amount", Titles.Amount);
            GridViewHelper.AddDataBoundControl(boundFields, "TransactionTs", Titles.TransactionTimestamp, "{0:d}");
            GridViewHelper.AddDataBoundControl(boundFields, "User", Titles.User);
            GridViewHelper.AddDataBoundControl(boundFields, "StatementReference", Titles.StatementReference);

            if (book != SubTranBook.Receipt)
            {
                GridViewHelper.AddDataBoundControl(boundFields, "book", Titles.Book);
            }

            GridViewHelper.AddDataBoundControl(boundFields, "FlagBackgroundColor", Titles.FlagBackgroundColor);
            GridViewHelper.AddDataBoundControl(boundFields, "FlagForegroundColor", Titles.FlagForegroundColor);

            // BoundField defaults: HTML-encoded values.
            foreach (GridColumn field in boundFields)
            {
                grid.Add(new MixERPGridColumn
                {
                    DataField = field.DataField,
                    HeaderText = field.HeaderText,
                    DataFormatString = field.DataFormatString,
                    HeaderCssClass = field.HeaderCssClass,
                    ItemCssClass = field.ItemCssClass,
                    HtmlEncode = true
                });
            }
        }

        /// <summary>
        ///     The Actions (header width 90px, applied by the component's stylesheet rule) and Select template columns.
        ///     Their cells are filled per row with <see cref="StockTransactionViewActionTemplate" /> and
        ///     <see cref="StockTransactionViewSelectTemplate" /> (TemplateField.ItemTemplate) in the RowCreated callback.
        /// </summary>
        private static void AddTemplateFields(IList<MixERPGridColumn> grid)
        {
            MixERPGridColumn actionTemplateField = new MixERPGridColumn();
            actionTemplateField.HeaderText = Titles.Actions;

            grid.Add(actionTemplateField);

            MixERPGridColumn checkBoxTemplateField = new MixERPGridColumn();
            checkBoxTemplateField.HeaderText = Titles.Select;
            grid.Add(checkBoxTemplateField);
        }

        /// <summary>
        ///     The Actions cell of a row: checklist, print and go-to-top anchors. <see cref="ChecklistAnchorHref" /> and
        ///     <see cref="PrintAnchorOnClick" /> (set by RowDataBound) are read when the cell renders.
        /// </summary>
        public class StockTransactionViewActionTemplate : IDisposable
        {
            private bool disposed;

            /// <summary>HtmlAnchor.HRef of the checklist anchor; no href attribute is rendered when null.</summary>
            public string ChecklistAnchorHref { get; set; }

            /// <summary>The onclick attribute of the print anchor; not rendered when null.</summary>
            public string PrintAnchorOnClick { get; set; }

            /// <summary>
            ///     Instantiates the template for a row. The ids follow ClientIDMode.Predictable of the original anchors.
            /// </summary>
            public RenderFragment InstantiateIn(int rowIndex)
            {
                string suffix = rowIndex.ToString(CultureInfo.InvariantCulture);

                return builder =>
                {
                    builder.OpenElement(0, "a");
                    builder.AddAttribute(1, "id", "ProductViewGridView_ChecklistAnchor_" + suffix);
                    builder.AddAttribute(2, "title", Labels.GoToChecklistWindow);

                    if (this.ChecklistAnchorHref != null)
                    {
                        builder.AddAttribute(3, "href", this.ChecklistAnchorHref);
                    }

                    builder.OpenElement(4, "i");
                    builder.AddAttribute(5, "class", "list icon");
                    builder.CloseElement();
                    builder.CloseElement();

                    builder.OpenElement(6, "a");
                    builder.AddAttribute(7, "id", "ProductViewGridView_PrintAnchor_" + suffix);
                    builder.AddAttribute(8, "title", Titles.Print);

                    if (this.PrintAnchorOnClick != null)
                    {
                        builder.AddAttribute(9, "onclick", this.PrintAnchorOnClick);
                    }

                    builder.OpenElement(10, "i");
                    builder.AddAttribute(11, "class", "print icon");
                    builder.CloseElement();
                    builder.CloseElement();

                    builder.OpenElement(12, "a");
                    builder.AddAttribute(13, "title", Labels.GoToTop);
                    builder.AddAttribute(14, "onclick", "window.scroll(0);");
                    builder.OpenElement(15, "i");
                    builder.AddAttribute(16, "class", "arrow up icon");
                    builder.CloseElement();
                    builder.CloseElement();
                };
            }

            #region IDisposable

            public void Dispose()
            {
                if (!this.disposed)
                {
                    this.Dispose(true);
                    GC.SuppressFinalize(this);
                }
            }

            protected virtual void Dispose(bool disposing)
            {
                if (!this.disposed)
                {
                    if (disposing)
                    {
                        this.ChecklistAnchorHref = null;
                        this.PrintAnchorOnClick = null;
                    }

                    this.disposed = true;
                }
            }

            #endregion
        }

        /// <summary>
        ///     The Select cell of a row: a Semantic UI toggle checkbox read by the client script getSelectedItems().
        /// </summary>
        public class StockTransactionViewSelectTemplate : IDisposable
        {
            private bool disposed;
            private string checkBoxId;

            public RenderFragment InstantiateIn(int rowIndex)
            {
                this.checkBoxId = "ProductViewGridView_SelectCheckBox_" + rowIndex.ToString(CultureInfo.InvariantCulture);
                string id = this.checkBoxId;

                return builder =>
                {
                    builder.OpenElement(0, "div");
                    builder.AddAttribute(1, "class", "ui toggle checkbox");

                    builder.OpenElement(2, "input");
                    builder.AddAttribute(3, "type", "checkbox");
                    builder.AddAttribute(4, "id", id);
                    builder.AddAttribute(5, "name", id);
                    builder.CloseElement();

                    //Added for compatibility with Semantic UI
                    builder.OpenElement(6, "label");
                    builder.CloseElement();

                    builder.CloseElement();
                };
            }

            #region IDisposable

            public void Dispose()
            {
                if (!this.disposed)
                {
                    this.Dispose(true);
                    GC.SuppressFinalize(this);
                }
            }

            protected virtual void Dispose(bool disposing)
            {
                if (!this.disposed)
                {
                    if (disposing)
                    {
                        this.checkBoxId = null;
                    }

                    this.disposed = true;
                }
            }

            #endregion
        }
    }
}
