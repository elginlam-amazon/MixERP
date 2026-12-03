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
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Core.Modules.Finance.Data.Helpers;
using MixERP.Net.Entities;
using MixERP.Net.Entities.Core;
using MixERP.Net.Entities.Transactions;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using MixERP.Net.TransactionGovernor;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.Flag;

namespace MixERP.Net.Core.Modules.Finance.Reports
{
    /// <summary>
    ///     The code-behind of AccountStatement.ascx (AccountStatement.ascx.cs). AccountStatement.ascx and
    ///     AccountStatementPopup.ascx both declared Inherits="MixERP.Net.Core.Modules.Finance.Reports.AccountStatement";
    ///     the two pages now inherit this class and render its <see cref="Placeholder1" /> fragment
    ///     (AccountStatementBase.razor: CreateHeader, CreateTopPanel, CreateTabs, CreateFlagPanel, CreateReconcileModal).
    /// </summary>
    [CLSCompliant(false)]
    public abstract partial class AccountStatementBase : MixERPUserControl
    {
        private static readonly string[] PostedInputIds = { "AccountNumberInputText", "FromDateTextBox", "ToDateTextBox", "SelectedValuesHidden" };

        private string catalog;
        private int officeId;

        /// <summary>accountNumberInputText.Value</summary>
        private string accountNumberInputText;

        /// <summary>fromDateTextBox.Text / toDateTextBox.Text</summary>
        private string fromDateText;

        private string toDateText;

        /// <summary>selectedValuesHidden.Value (written by getSelectedItems()).</summary>
        private string selectedValuesHidden;

        /// <summary>statementGridView (null = not bound: the GridView rendered nothing).</summary>
        private List<DbGetAccountStatementResult> statementDataSource;

        private List<MixERPGridColumn> statementColumns;
        private int gridBindCounter;
        private bool gridRebound;

        /// <summary>accountOverviewTab content (CreateAccountOverviewPanel has run).</summary>
        private bool accountOverviewCreated;

        /// <summary>headerLiteral.Text / descriptionLiteral.Text</summary>
        private string headerLiteral;

        private string descriptionLiteral;

        /// <summary>The body rows of AccountOverViewGrid (AddBodyRow: text, definition).</summary>
        private List<KeyValuePair<string, string>> accountOverviewRows;

        [Inject]
        private IJSRuntime JS { get; set; }

        private bool HasStatementRows
        {
            get { return this.statementDataSource != null && this.statementDataSource.Count > 0; }
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            this.catalog = AppUsers.GetCurrentUserDB();
            this.officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();

            // CreateHeader, CreateTopPanel, CreateTabs (CreateFormPanel + CreateGridPanel), CreateFlagPanel and
            // CreateReconcileModal are the Placeholder1 markup; the DateTextBox OfficeId/Mode setters filled the dates.
            this.fromDateText = ReportPageHelper.GetFrequencyDateText(this.catalog, this.officeId, FrequencyType.FiscalYearStartDate);
            this.toDateText = ReportPageHelper.GetFrequencyDateText(this.catalog, this.officeId, FrequencyType.FiscalYearEndDate);
            this.CreateColumns();

            this.AutoInitialize();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                this.gridRebound = false;

                // The circuit replaced the prerendered DOM: AccountStatement.js re-initializes the new elements
                // (tabs, account list, cascading pair, flagged rows), as its document-ready handler did on load.
                await ReportPageHelper.InvokePageFunctionAsync(this.JS, "accountStatementInitialize", true).ConfigureAwait(true);
                return;
            }

            if (!this.gridRebound)
            {
                return;
            }

            this.gridRebound = false;

            // After a postback the page script ran again on the new grid (createFlaggedRows).
            await ReportPageHelper.InvokePageFunctionAsync(this.JS, "accountStatementGridRebound").ConfigureAwait(true);
        }

        private void AutoInitialize()
        {
            string accountNumber = ReportPageHelper.GetQueryValue(this.Navigation, "AccountNumber");
            long accountId = Conversion.TryCastLong(ReportPageHelper.GetQueryValue(this.Navigation, "AccountId"));
            DateTime from = Conversion.TryCastDate(ReportPageHelper.GetQueryValue(this.Navigation, "From"));
            DateTime to = Conversion.TryCastDate(ReportPageHelper.GetQueryValue(this.Navigation, "To"));

            if (!string.IsNullOrWhiteSpace(accountNumber))
            {
                this.accountNumberInputText = accountNumber;
            }
            else
            {
                if (accountId > 0)
                {
                    accountNumber = AccountHelper.GetAccountNumberByAccountId(AppUsers.GetCurrentUserDB(), accountId);

                    this.accountNumberInputText = accountNumber;
                }
                else
                {
                    return;
                }
            }

            if (from != DateTime.MinValue)
            {
                this.fromDateText = from.Date.ToShortDateString();
            }

            if (to != DateTime.MinValue)
            {
                this.toDateText = to.Date.ToShortDateString();
            }

            this.BindGridView();
            this.CreateAccountOverviewPanel();
        }

        /// <summary>
        ///     The values a postback carried: the account number (written by the cascading select through jQuery), the
        ///     date pickers and SelectedValuesHidden (written by getSelectedItems()).
        /// </summary>
        private async Task ReadPostedValuesAsync()
        {
            string[] values = await ReportPageHelper.ReadValuesAsync(this.JS, PostedInputIds).ConfigureAwait(true);

            if (values == null)
            {
                return;
            }

            this.accountNumberInputText = values[0] ?? this.accountNumberInputText;
            this.fromDateText = values[1] ?? this.fromDateText;
            this.toDateText = values[2] ?? this.toDateText;
            this.selectedValuesHidden = values[3] ?? this.selectedValuesHidden;
        }

        private async Task Flag_Updated(FlagUpdatedEventArgs e)
        {
            await this.ReadPostedValuesAsync().ConfigureAwait(true);

            int flagTypeId = e.FlagId;

            const string resource = "account_statement";
            const string resourceKey = "transaction_code";

            int userId = AppUsers.GetCurrent().View.UserId.ToInt();

            Flags.CreateFlag(AppUsers.GetCurrentUserDB(), userId, flagTypeId, resource, resourceKey,
                this.GetSelectedValues());

            this.BindGridView();
            this.CreateAccountOverviewPanel();
        }

        private Collection<string> GetSelectedValues()
        {
            string selectedValues = this.selectedValuesHidden;

            if (string.IsNullOrWhiteSpace(selectedValues))
            {
                return new Collection<string>();
            }

            Collection<string> values = new Collection<string>();

            foreach (string value in selectedValues.Split(','))
            {
                values.Add(value);
            }

            return values;
        }

        #region IDisposable

        protected override void Dispose(bool disposing)
        {
            if (disposing && !this.IsDisposed)
            {
                // Dispose(bool): released the input/select/literal/date/hidden/button/grid controls.
                this.statementDataSource = null;
                this.statementColumns = null;
                this.accountOverviewRows = null;
                this.selectedValuesHidden = null;
            }

            base.Dispose(disposing);
        }

        #endregion IDisposable

        #region Account Overview Panel

        private void AddBodyRow(string text, string definition)
        {
            this.accountOverviewRows.Add(new KeyValuePair<string, string>(text, definition));
        }

        private void CreateAccountOverviewHeader()
        {
            this.headerLiteral = string.Empty;
            this.descriptionLiteral = string.Empty;
        }

        private void CreateAccountOverviewPanel()
        {
            // container.Controls.Clear(): the panel is rebuilt from scratch.
            this.accountOverviewRows = new List<KeyValuePair<string, string>>();

            this.CreateAccountOverviewHeader();
            this.CreateAccountOverviewTable();
            this.accountOverviewCreated = true;
        }

        private void CreateAccountOverviewTable()
        {
            // AccountOverViewGrid ("ui definition table"): CreateTableHeader is markup.
            this.CreateTableBody();
        }

        private void CreateTableBody()
        {
            if (this.accountNumberInputText == null)
            {
                return;
            }

            string accountNumber = this.accountNumberInputText;
            AccountView view = Data.Reports.AccountStatement.GetAccountOverview(AppUsers.GetCurrentUserDB(),
                accountNumber);

            if (view == null)
            {
                return;
            }

            this.headerLiteral = view.Account;

            this.AddBodyRow(Titles.AccountNumber, view.AccountNumber);
            this.AddBodyRow(Titles.ExternalCode, view.ExternalCode);
            this.AddBodyRow(Titles.BaseCurrency, view.CurrencyCode);
            this.AddBodyRow(Titles.AccountMaster, view.AccountMasterCode);
            this.AddBodyRow(Titles.Confidential, Conversion.TryCastString(view.Confidential));
            this.AddBodyRow(Titles.IsSystemAccount, Conversion.TryCastString(view.SysType));
            this.AddBodyRow(Titles.NormallyDebit, Conversion.TryCastString(view.NormallyDebit));
            this.AddBodyRow(Titles.ParentAccount, view.ParentAccountNumber);
        }

        #endregion Account Overview Panel

        #region Form

        private void BindGridView()
        {
            DateTime from = Conversion.TryCastDate(this.fromDateText);
            DateTime to = Conversion.TryCastDate(this.toDateText);
            int userId = AppUsers.GetCurrent().View.UserId.ToInt();
            string accountNumber = this.accountNumberInputText;
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();

            IEnumerable<DbGetAccountStatementResult> result =
                Data.Reports.AccountStatement.GetAccountStatement(AppUsers.GetCurrentUserDB(), from, to, userId,
                    accountNumber, officeId);

            // DataBind() enumerated the source once; a null source bound no rows.
            this.statementDataSource = result == null ? new List<DbGetAccountStatementResult>() : result.ToList();

            // StatementGridViewDataBound (header → <thead>) is done by MixERPGridView when there are rows.
            this.gridBindCounter++;
            this.gridRebound = true;
        }

        private async Task ShowButton_Click()
        {
            await this.ReadPostedValuesAsync().ConfigureAwait(true);

            this.BindGridView();
            this.CreateAccountOverviewPanel();
        }

        #endregion Form

        #region GridPanel

        private void CreateColumns()
        {
            this.statementColumns = new List<MixERPGridColumn>();

            this.AddTemplateFields();
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "TranCode", Titles.TranCode);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "ValueDate", Titles.ValueDate, "{0:d}");
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "BookDate", Titles.BookDate, "{0:d}");
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "Debit", Titles.Debit, "{0:N}", true);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "Credit", Titles.Credit, "{0:N}", true);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "Balance", Titles.Balance, "{0:N}", true);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "StatementReference", Titles.StatementReference);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "Office", Titles.Office);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "Book", Titles.Book);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "AccountNumber", Titles.AccountNumber);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "Account", Titles.Account);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "FlagBg", string.Empty);
            ReportPageHelper.AddDataBoundControl(this.statementColumns, "FlagFg", string.Empty);
        }

        #region Template Fields

        private void AddTemplateFields()
        {
            MixERPGridColumn actionTemplateField = new MixERPGridColumn();
            actionTemplateField.HeaderText = string.Empty;
            actionTemplateField.CellTemplate = this.ActionTemplate;
            this.statementColumns.Add(actionTemplateField);

            GridViewHelper.GridViewSelectTemplate selectTemplate = new GridViewHelper.GridViewSelectTemplate();

            MixERPGridColumn checkBoxTemplateField = new MixERPGridColumn();
            checkBoxTemplateField.HeaderText = Titles.Select;
            checkBoxTemplateField.CellTemplate = item => selectTemplate.Template;
            this.statementColumns.Add(checkBoxTemplateField);
        }

        #endregion Template Fields

        #endregion GridPanel
    }
}
