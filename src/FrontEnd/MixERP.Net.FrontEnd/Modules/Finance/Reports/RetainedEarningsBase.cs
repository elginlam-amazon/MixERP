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
using System.Data;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Entities;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.Core.Modules.Finance.Reports
{
    /// <summary>
    ///     The code-behind of RetainedEarnings.ascx (RetainedEarnings.ascx.cs). RetainedEarnings.ascx and
    ///     RetainedEarningsPopup.ascx both declared Inherits="MixERP.Net.Core.Modules.Finance.Reports.RetainedEarnings";
    ///     the two pages now inherit this class and render its <see cref="Placeholder1" /> fragment
    ///     (RetainedEarningsBase.razor).
    /// </summary>
    [CLSCompliant(false)]
    public abstract partial class RetainedEarningsBase : MixERPUserControl
    {
        private static readonly string[] PostedInputIds = { "DateTextBox", "FactorInputText" };

        private string catalog;
        private int officeId;

        /// <summary>dateTextBox.Text</summary>
        private string dateText;

        /// <summary>factorInputText.Value</summary>
        private string factorText = "1000";

        private List<MixERPGridColumn> columns;
        private DataTable gridDataSource;
        private int gridBindCounter;

        [Inject]
        private IJSRuntime JS { get; set; }

        private bool HasRows
        {
            get { return this.gridDataSource != null && this.gridDataSource.Rows.Count > 0; }
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            this.CreateTopPanel();
            this.SetQueryParameters();

            // if (!this.Page.IsPostBack) this.BindGrid(); — the component is initialized once per page visit.
            this.BindGrid();
        }

        private void SetQueryParameters()
        {
            DateTime date = Conversion.TryCastDate(ReportPageHelper.GetQueryValue(this.Navigation, "Date"));
            int factor = Conversion.TryCastInteger(ReportPageHelper.GetQueryValue(this.Navigation, "Factor"));

            if (!Conversion.IsEmptyDate(date))
            {
                this.dateText = date.ToShortDateString();
            }

            if (factor > 0)
            {
                this.factorText = factor.ToString(CultureInfo.CurrentUICulture);
            }
        }

        #region IDispoable

        protected override void Dispose(bool disposing)
        {
            if (disposing && !this.IsDisposed)
            {
                // Dispose(bool): released the date text box, factor input, buttons and the grid (+ its handlers).
                this.gridDataSource = null;
                this.columns = null;
            }

            base.Dispose(disposing);
        }

        #endregion

        #region Grid

        private void CreateBoundFields()
        {
            this.columns = new List<MixERPGridColumn>();
            ReportPageHelper.AddDataBoundControl(this.columns, "value_date", Titles.ValueDate, "{0:d}");
            ReportPageHelper.AddDataBoundControl(this.columns, "tran_code", Titles.TranCode);
            ReportPageHelper.AddDataBoundControl(this.columns, "statement_reference", Titles.StatementReference);
            ReportPageHelper.AddDataBoundControl(this.columns, "debit", Titles.Debit, "{0:N}", true);
            ReportPageHelper.AddDataBoundControl(this.columns, "credit", Titles.Credit, "{0:N}", true);
            ReportPageHelper.AddDataBoundControl(this.columns, "balance", Titles.Balance, "{0:N}", true);
            ReportPageHelper.AddDataBoundControl(this.columns, "office", Titles.Office);
            ReportPageHelper.AddDataBoundControl(this.columns, "account", Titles.Account);
        }

        private void Grid_RowDataBound(MixERPGridRowEventArgs e)
        {
            // Empty in the original.
        }

        #endregion

        #region Top Panel

        private void CreateTopPanel()
        {
            // AddDateField: DateTextBox OfficeId/Mode setters (FiscalYearEndDate) filled the text before
            // SetQueryParameters ran. CreateForm / CreateGridPanel are the Placeholder1 markup.
            this.catalog = AppUsers.GetCurrentUserDB();
            this.officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            this.dateText = ReportPageHelper.GetFrequencyDateText(this.catalog, this.officeId, FrequencyType.FiscalYearEndDate);

            this.CreateBoundFields();
        }

        #region Form Segment

        private void BindGrid()
        {
            DateTime date = Conversion.TryCastDate(this.dateText);
            int factor = Conversion.TryCastInteger(this.factorText);
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();

            this.gridDataSource = Data.Reports.RetainedEarnings.GetRetainedEarningStatementDataTable(AppUsers.GetCurrentUserDB(), date, officeId, factor);
            this.gridBindCounter++;
        }

        private async Task ShowButton_Click()
        {
            // The postback carried the current input values (the date picker writes the input through jQuery).
            string[] values = await ReportPageHelper.ReadValuesAsync(this.JS, PostedInputIds).ConfigureAwait(true);

            if (values != null)
            {
                this.dateText = values[0] ?? this.dateText;
                this.factorText = values[1] ?? this.factorText;
            }

            this.BindGrid();
        }

        #endregion

        #endregion
    }
}
