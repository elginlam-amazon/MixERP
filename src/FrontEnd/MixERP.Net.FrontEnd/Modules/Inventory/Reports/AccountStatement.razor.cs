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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Core.Modules.Inventory.Data.Helpers;
using MixERP.Net.Core.Modules.Inventory.Data.Reports;
using MixERP.Net.Entities.Core;
using MixERP.Net.Entities.Transactions;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using MixERP.Net.TransactionGovernor;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.Flag;
using PetaPoco;

namespace MixERP.Net.Core.Modules.Inventory.Reports
{
    /// <summary>
    ///     The stock account statement of an item in a store (transaction statement grid + item overview tab).
    ///     Port of AccountStatement.ascx.cs; the imperative control tree is the markup of AccountStatement.razor.
    /// </summary>
    public partial class AccountStatement : MixERPUserControl
    {
        /// <summary>
        ///     The inputs a postback carried. jQuery writes the item code (cascading pair), the date pickers and both
        ///     hidden fields without raising the DOM events Blazor binds to, so they are read at event time.
        /// </summary>
        private static readonly string[] PostedInputIds =
        {
            "ItemCodeInputText", "FromDateTextBox", "ToDateTextBox", "StoreIdHidden", "SelectedValuesHidden"
        };

        private string catalog;
        private int officeId;

        // itemCodeInputText.Value, fromDateTextBox.Text, toDateTextBox.Text, storeIdHidden.Value, selectedValuesHidden.Value
        private string itemCodeText;
        private string fromDateText;
        private string toDateText;
        private string storeIdHiddenValue;
        private string selectedValuesHiddenValue;

        // statementGridView (CreateGridView / CreateColumns / BindGridView)
        private IList<MixERPGridColumn> statementColumns;
        private IEnumerable<DbGetStockAccountStatementResult> statementDataSource;
        private int gridLoadCounter;
        private bool gridRebound;

        // accountOverviewTab / headerLiteral (CreateAccountOverviewPanel)
        private bool accountOverviewCreated;
        private string headerLiteralText;
        private List<KeyValuePair<string, string>> accountOverviewRows = new List<KeyValuePair<string, string>>();

        [Inject]
        private IJSRuntime JS { get; set; }

        // this.Request.QueryString["X"]
        [SupplyParameterFromQuery(Name = "ItemCode")]
        public string ItemCodeQuery { get; set; }

        [SupplyParameterFromQuery(Name = "ItemId")]
        public string ItemIdQuery { get; set; }

        [SupplyParameterFromQuery(Name = "From")]
        public string FromQuery { get; set; }

        [SupplyParameterFromQuery(Name = "To")]
        public string ToQuery { get; set; }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            // CreateHeader, CreateTopPanel, CreateTabs and CreateFlagPanel are markup. The DateTextBoxes and the
            // FlagControl receive AppUsers.GetCurrentUserDB() and the office id, as in AddFromDateTextBox /
            // AddToDateTextBox / CreateFlagPanel.
            this.catalog = AppUsers.GetCurrentUserDB();
            this.officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            this.statementColumns = this.CreateColumns();

            this.AutoInitialize();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender && !this.gridRebound)
            {
                return;
            }

            this.gridRebound = false;

            try
            {
                // Was the $(document).ready body of AccountStatement.js; a postback re-ran it on the new grid.
                await this.JS.InvokeVoidAsync("initInventoryAccountStatement").ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit closed before the script could run; there is no page to bind to.
            }
        }

        private void AutoInitialize()
        {
            if (!this.ApplyQueryValues())
            {
                return;
            }

            this.BindGridView();
            this.CreateAccountOverviewPanel();
        }

        /// <summary>
        ///     The first part of AutoInitialize: the ItemCode (or ItemId → item code) and From/To query values are
        ///     written into the item code input and the date text boxes. Returns false when neither ItemCode nor a valid
        ///     ItemId was supplied (AutoInitialize returned early).
        /// </summary>
        private bool ApplyQueryValues()
        {
            string itemCode = this.ItemCodeQuery;
            int itemId = Conversion.TryCastInteger(this.ItemIdQuery);
            DateTime from = Conversion.TryCastDate(this.FromQuery);
            DateTime to = Conversion.TryCastDate(this.ToQuery);

            if (!string.IsNullOrWhiteSpace(itemCode))
            {
                this.itemCodeText = itemCode;
            }
            else
            {
                if (itemId > 0)
                {
                    itemCode = Items.GetItemCodeByItemId(AppUsers.GetCurrentUserDB(), itemId);

                    this.itemCodeText = itemCode;
                }
                else
                {
                    return false;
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

            return true;
        }

        /// <summary>
        ///     The postback lifecycle of the original: the control was loaded and OnControlLoad (AutoInitialize, which
        ///     wrote the ItemCode/ItemId and From/To query values into the inputs) ran during the page's Init phase,
        ///     BEFORE ASP.NET applied the posted form values. The posted item code, dates and hidden fields therefore won,
        ///     and the event handler (Show / flag Update) ran with what the user entered. Only the posted values are read
        ///     here; the query values are applied once, on the initial load (AutoInitialize).
        /// </summary>
        private async Task LoadPostbackAsync()
        {
            await this.ReadPostedValuesAsync().ConfigureAwait(true);
        }

        private async Task ReadPostedValuesAsync()
        {
            string[] values;

            try
            {
                values = await this.JS.InvokeAsync<string[]>("mixerpInventoryReadValues", new object[] { PostedInputIds }).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the current values.
                return;
            }

            if (values == null || values.Length < PostedInputIds.Length)
            {
                return;
            }

            this.itemCodeText = values[0] ?? this.itemCodeText;
            this.fromDateText = values[1] ?? this.fromDateText;
            this.toDateText = values[2] ?? this.toDateText;
            this.storeIdHiddenValue = values[3] ?? this.storeIdHiddenValue;
            this.selectedValuesHiddenValue = values[4] ?? this.selectedValuesHiddenValue;
        }

        private async Task Flag_Updated(FlagUpdatedEventArgs e)
        {
            await this.LoadPostbackAsync().ConfigureAwait(true);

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
            string selectedValues = this.selectedValuesHiddenValue;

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
                // Dispose(bool): released the overview tab, header literal, inputs, hidden fields, show button,
                // grid and date text boxes.
                this.statementDataSource = null;
                this.accountOverviewRows = new List<KeyValuePair<string, string>>();
                this.headerLiteralText = null;
                this.selectedValuesHiddenValue = null;
                this.storeIdHiddenValue = null;
            }

            base.Dispose(disposing);
        }

        #endregion IDisposable

        #region Account Overview Panel

        private void CreateAccountOverviewPanel()
        {
            // container.Controls.Clear(); CreateAccountOverviewHeader (a new, empty literal); CreateAccountOverviewTable.
            this.accountOverviewCreated = true;
            this.headerLiteralText = string.Empty;
            this.accountOverviewRows = new List<KeyValuePair<string, string>>();

            this.CreateTableBody();
        }

        private void CreateTableBody()
        {
            ItemView view =
                Factory.Get<ItemView>(AppUsers.GetCurrentUserDB(), "SELECT * FROM core.item_view WHERE item_code=@0",
                    this.itemCodeText).FirstOrDefault();

            if (view == null)
            {
                return;
            }

            this.headerLiteralText = view.ItemName;
            this.AddBodyRow(Titles.ItemCode, view.ItemCode);
            this.AddBodyRow(Titles.ItemName, view.ItemName);
            this.AddBodyRow(Titles.ItemGroup, view.ItemGroup);
            this.AddBodyRow(Titles.ItemType, view.ItemType);
            this.AddBodyRow(Titles.Brand, view.Brand);
            this.AddBodyRow(Titles.PreferredSupplier, view.PreferredSupplier);
            this.AddBodyRow(Titles.LeadTime, view.LeadTimeInDays.ToString());
            this.AddBodyRow(Titles.UnitName, view.Unit);
            this.AddBodyRow(Titles.BaseUnitName, view.BaseUnit);
            this.AddBodyRow(Titles.ReorderUnitName, view.ReorderUnit);
        }

        private void AddBodyRow(string text, string definition)
        {
            this.accountOverviewRows.Add(new KeyValuePair<string, string>(text, definition));
        }

        #endregion Account Overview Panel

        #region Form

        private void BindGridView()
        {
            DateTime from = Conversion.TryCastDate(this.fromDateText);
            DateTime to = Conversion.TryCastDate(this.toDateText);
            int userId = AppUsers.GetCurrent().View.UserId.ToInt();
            string itemCode = this.itemCodeText;
            int storeId = Conversion.TryCastInteger(this.storeIdHiddenValue);

            if (string.IsNullOrWhiteSpace(itemCode))
            {
                return;
            }

            if (storeId.Equals(0))
            {
                return;
            }

            // DataBind enumerated the result immediately; StatementGridViewDataBound (header row → thead) is done by
            // the grid itself after a bind with rows.
            this.statementDataSource = StockItems.GetAccountStatement(AppUsers.GetCurrentUserDB(), from, to,
                userId, itemCode, storeId).ToList();
            this.gridLoadCounter++;
            this.gridRebound = true;
        }

        private async Task ShowButton_Click()
        {
            await this.LoadPostbackAsync().ConfigureAwait(true);

            this.BindGridView();
            this.CreateAccountOverviewPanel();
        }

        #endregion Form

        #region GridPanel

        private IList<MixERPGridColumn> CreateColumns()
        {
            List<MixERPGridColumn> columns = new List<MixERPGridColumn>();

            // AddTemplateFields
            columns.Add(new MixERPGridColumn
            {
                HeaderText = string.Empty,
                CellTemplate = ActionTemplate
            });

            columns.Add(new MixERPGridColumn
            {
                HeaderText = Titles.Select,
                CellTemplate = item => new GridViewHelper.GridViewSelectTemplate().ToRenderFragment()
            });

            AddDataBoundControl(columns, "TranCode", Titles.TranCode);
            AddDataBoundControl(columns, "ValueDate", Titles.ValueDate, "{0:d}");
            AddDataBoundControl(columns, "Debit", Titles.Debit, "{0:N}", true);
            AddDataBoundControl(columns, "Credit", Titles.Credit, "{0:N}", true);
            AddDataBoundControl(columns, "Balance", Titles.Balance, "{0:N}", true);
            AddDataBoundControl(columns, "StatementReference", Titles.StatementReference);

            AddDataBoundControl(columns, "Book", Titles.Book);
            AddDataBoundControl(columns, "ItemCode", Titles.ItemCode);
            AddDataBoundControl(columns, "ItemName", Titles.ItemName);
            AddDataBoundControl(columns, "FlagBg", string.Empty);
            AddDataBoundControl(columns, "FlagFg", string.Empty);

            return columns;
        }

        /// <summary>
        ///     GridViewHelper.AddDataBoundControl for MixERPGridView columns: a BoundField with the header text, the format
        ///     string and, when right-aligned, the "text right" header and item classes.
        /// </summary>
        private static void AddDataBoundControl(ICollection<MixERPGridColumn> columns, string dataField, string headerText, string dataFormatString = "", bool alignRight = false)
        {
            MixERPGridColumn field = new MixERPGridColumn();
            field.DataField = dataField;
            field.HeaderText = headerText;
            field.DataFormatString = dataFormatString;

            if (alignRight)
            {
                field.HeaderCssClass = "text right";
                field.ItemCssClass = "text right";
            }

            columns.Add(field);
        }

        #endregion GridPanel
    }
}
