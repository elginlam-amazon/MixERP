using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Common.Models;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.TransactionViewFactory.Helpers
{
    internal static class GridViewColumnHelper
    {
        internal static void AddColumns(IList<MixERPGridColumn> grid)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            grid.Clear();

            AddTemplateFields(grid);

            List<GridColumn> boundFields = new List<GridColumn>();

            GridViewHelper.AddDataBoundControl(boundFields, "TransactionMasterId", Titles.Id);
            GridViewHelper.AddDataBoundControl(boundFields, "TransactionCode", Titles.TranCode);
            GridViewHelper.AddDataBoundControl(boundFields, "Book", Titles.Book);
            GridViewHelper.AddDataBoundControl(boundFields, "ValueDate", Titles.ValueDate, "{0:d}");
            GridViewHelper.AddDataBoundControl(boundFields, "ReferenceNumber", Titles.ReferenceNumber);
            GridViewHelper.AddDataBoundControl(boundFields, "StatementReference", Titles.StatementReference);

            GridViewHelper.AddDataBoundControl(boundFields, "PostedBy", Titles.PostedBy);
            GridViewHelper.AddDataBoundControl(boundFields, "Office", Titles.Office);

            GridViewHelper.AddDataBoundControl(boundFields, "Status", Titles.Status);
            GridViewHelper.AddDataBoundControl(boundFields, "VerifiedBy", Titles.VerifiedBy);
            GridViewHelper.AddDataBoundControl(boundFields, "VerifiedOn", Titles.VerifiedOn, "{0:g}");
            GridViewHelper.AddDataBoundControl(boundFields, "Reason", Titles.Reason);
            GridViewHelper.AddDataBoundControl(boundFields, "TransactionTs", Titles.TransactionTimestamp, "{0:g}");
            GridViewHelper.AddDataBoundControl(boundFields, "FlagBg", "FlagBg");
            GridViewHelper.AddDataBoundControl(boundFields, "FlagFg", "FlagFg");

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

        private static void AddTemplateFields(IList<MixERPGridColumn> grid)
        {
            MixERPGridColumn actionTemplateField = new MixERPGridColumn();
            actionTemplateField.HeaderText = Titles.Actions;
            actionTemplateField.CellTemplate = item => new JournalViewActionTemplate().InstantiateIn();

            grid.Add(actionTemplateField);

            MixERPGridColumn checkBoxTemplateField = new MixERPGridColumn();
            checkBoxTemplateField.HeaderText = Titles.Select;
            checkBoxTemplateField.CellTemplate = item => new GridViewHelper.GridViewSelectTemplate();
            grid.Add(checkBoxTemplateField);
        }

        /// <summary>
        ///     The Actions cell of a row (formerly an ITemplate): checklist, preview, stock detail and go-to-top icons,
        ///     handled by the client functions in TransactionViewFactory.js.
        /// </summary>
        internal class JournalViewActionTemplate
        {
            public RenderFragment InstantiateIn()
            {
                return builder =>
                {
                    builder.OpenElement(0, "i");
                    builder.AddAttribute(1, "class", "icon list layout");
                    builder.AddAttribute(2, "onclick", "showCheckList(this);");
                    builder.CloseElement();

                    builder.OpenElement(3, "i");
                    builder.AddAttribute(4, "class", "icon print");
                    builder.AddAttribute(5, "onclick", "showPreview(this);");
                    builder.CloseElement();

                    builder.OpenElement(6, "i");
                    builder.AddAttribute(7, "class", "icon grid layout");
                    builder.AddAttribute(8, "onclick", "showStockDetail(this);");
                    builder.CloseElement();

                    builder.OpenElement(9, "i");
                    builder.AddAttribute(10, "class", "icon chevron circle up");
                    builder.AddAttribute(11, "onclick", "window.scroll(0);");
                    builder.CloseElement();
                };
            }
        }
    }
}
