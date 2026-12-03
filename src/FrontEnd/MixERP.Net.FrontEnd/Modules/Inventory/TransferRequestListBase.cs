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
using MixERP.Net.Entities.Contracts;
using MixERP.Net.ApplicationState;
using MixERP.Net.Entities.Transactions;
using MixERP.Net.Framework;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using MixERP.Net.TransactionGovernor;
using MixERP.Net.WebControls.Common.Helpers;
using MixERP.Net.WebControls.Flag;
using PetaPoco;

namespace MixERP.Net.Core.Modules.Inventory
{
    /// <summary>
    ///     The shared code-behind of the four stock transfer list pages. In WebForms TransferRequest.ascx,
    ///     TransferAcknowledgement.ascx, TransferAuthorization.ascx and TransferDelivery.ascx all declared
    ///     Inherits="MixERP.Net.Core.Modules.Inventory.TransferRequest" (TransferRequest.ascx.cs). The pages now inherit this
    ///     class; each passes its filter defaults (the value="" attributes of AuthorizedTextBox, DeliveredTextBox and
    ///     ReceivedTextBox) to the constructor. The shared filter form and the grid/flag/hidden-field area
    ///     (GridViewPlaceholder) are the <see cref="FilterForm" /> and <see cref="GridArea" /> fragments
    ///     (TransferRequestListBase.razor).
    /// </summary>
    [CLSCompliant(false)]
    public abstract partial class TransferRequestListBase : MixERPUserControl, ITransaction
    {
        private static readonly string[] PostedInputIds =
        {
            "DateFromDateTextBox", "DateToDateTextBox", "OfficeTextBox", "StoreTextBox", "AuthorizedTextBox",
            "DeliveredTextBox", "ReceivedTextBox", "UserTextBox", "ReferenceNumberTextBox", "StatementReferenceTextBox",
            "SelectedValuesHidden"
        };

        private string catalog;
        private int officeId;

        private string dateFromText;
        private string dateToText;
        private string officeText = string.Empty;
        private string storeText = string.Empty;
        private string authorizedText;
        private string deliveredText;
        private string receivedText;
        private string userText = string.Empty;
        private string referenceNumberText = string.Empty;
        private string statementReferenceText = string.Empty;

        /// <summary>The posted-back value of the SelectedValuesHidden HiddenField (written by getSelectedItems()).</summary>
        private string selectedValuesHiddenValue;

        private IEnumerable<DbGetInventoryTransferRequestViewResult> gridDataSource;
        private int gridLoadCounter;
        private bool gridRebound;

        protected TransferRequestListBase(string authorized, string delivered, string received)
        {
            this.authorizedText = authorized;
            this.deliveredText = delivered;
            this.receivedText = received;
        }

        [Inject]
        private IJSRuntime JS { get; set; }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            this.catalog = AppUsers.GetCurrentUserDB();

            this.officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            this.InitializeDates();

            //AddGridView + BindGridView; AddFlagControl and AddHiddenField are markup (GridArea).
            this.BindGridView();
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
                //TransferRequest.js decorated the grid on $(window).load; every bind renders a new table.
                await this.JS.InvokeVoidAsync("initTransferRequestGrid").ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit closed before the script could run; there is no page to bind to.
            }
        }

        /// <summary>
        ///     DateFromDateTextBox.OfficeId / DateToDateTextBox.OfficeId: the DateTextBox setters filled the inputs with
        ///     the office's MonthStartDate / MonthEndDate (Mode="MonthStartDate" / "MonthEndDate") before the first bind.
        /// </summary>
        private void InitializeDates()
        {
            if (this.officeId.Equals(0))
            {
                return;
            }

            FrequencyDates dates = DatePersister.GetFrequencyDates(this.catalog, this.officeId);

            if (dates == null)
            {
                return;
            }

            this.dateFromText = dates.MonthStartDate.ToShortDateString();
            this.dateToText = dates.MonthEndDate.ToShortDateString();
        }

        private async Task ShowButton_Click()
        {
            //The postback carried the current filter values (the date pickers write the inputs through jQuery).
            await this.ReadPostedValuesAsync().ConfigureAwait(true);
            this.BindGridView();
        }

        private void BindGridView()
        {
            this.gridDataSource = this.GetDataSource().ToList();
            this.gridLoadCounter++;
            this.gridRebound = true;
        }

        private IEnumerable<DbGetInventoryTransferRequestViewResult> GetDataSource()
        {
            string catalog = AppUsers.GetCurrentUserDB();

            int userId = AppUsers.GetCurrent().View.UserId.ToInt();
            long loginId = AppUsers.GetCurrent().View.LoginId.ToLong();
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();

            DateTime from = Conversion.TryCastDate(this.dateFromText);
            DateTime to = Conversion.TryCastDate(this.dateToText);

            string office = this.officeText;
            string store = this.storeText;
            string authorized = this.authorizedText;
            string delivered = this.deliveredText;
            string received = this.receivedText;
            string user = this.userText;
            string referenceNumber = this.referenceNumberText;
            string statementReference = this.statementReferenceText;

            const string sql =
                @"SELECT * FROM transactions.get_inventory_transfer_request_view(@0::integer, @1::bigint, @2::integer,@3::date,@4::date,@5::text,@6::text,@7::text,@8::text,@9::text,@10::text,@11::text,@12::text);";
            return Factory.Get<DbGetInventoryTransferRequestViewResult>(catalog, sql, userId, loginId, officeId, from,
                to, office, store, authorized, delivered, received, user, referenceNumber, statementReference);
        }

        /// <summary>
        ///     Reads every input a postback carried (filter fields, date pickers and the SelectedValuesHidden field).
        ///     jQuery writes the date inputs and the hidden field without raising the events Blazor binds to.
        /// </summary>
        private async Task ReadPostedValuesAsync()
        {
            string[] values;

            try
            {
                values = await this.JS.InvokeAsync<string[]>("mixerpInventoryReadValues", new object[] { PostedInputIds }).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // No browser to read from: keep the bound values.
                return;
            }

            if (values == null || values.Length < PostedInputIds.Length)
            {
                return;
            }

            this.dateFromText = values[0] ?? this.dateFromText;
            this.dateToText = values[1] ?? this.dateToText;
            this.officeText = values[2] ?? this.officeText;
            this.storeText = values[3] ?? this.storeText;
            this.authorizedText = values[4] ?? this.authorizedText;
            this.deliveredText = values[5] ?? this.deliveredText;
            this.receivedText = values[6] ?? this.receivedText;
            this.userText = values[7] ?? this.userText;
            this.referenceNumberText = values[8] ?? this.referenceNumberText;
            this.statementReferenceText = values[9] ?? this.statementReferenceText;
            this.selectedValuesHiddenValue = values[10] ?? this.selectedValuesHiddenValue;
        }

        #region Flag

        /// <summary>
        ///     Raised by the FlagPopUnder Update button after its OnClientClick ("return getSelectedItems();") returned
        ///     true, which wrote the selection into SelectedValuesHidden.
        /// </summary>
        private async Task Flag_Updated(FlagUpdatedEventArgs e)
        {
            //The postback: OnControlLoad re-bound the grid with the posted filter values, then the event ran.
            await this.ReadPostedValuesAsync().ConfigureAwait(true);

            int flagTypeId = e.FlagId;

            const string resource = "transactions.inventory_transfer_requests";
            const string resourceKey = "inventory_transfer_request_id";

            if (string.IsNullOrWhiteSpace(resource))
            {
                throw new MixERPException(Warnings.CannotCreateFlagTransactionTableNull);
            }


            Flags.CreateFlag(AppUsers.GetCurrentUserDB(), AppUsers.GetCurrent().View.UserId.ToInt(), flagTypeId,
                resource, resourceKey,
                this.GetSelectedValues().Select(t => Conversion.TryCastString(t)).ToList().ToCollection());

            this.BindGridView();
        }

        private Collection<long> GetSelectedValues()
        {
            string selectedValues = this.selectedValuesHiddenValue;

            //Check if something was selected.
            if (string.IsNullOrWhiteSpace(selectedValues))
            {
                return new Collection<long>();
            }

            //Create a collection object to store the IDs.
            Collection<long> values = new Collection<long>();

            //Iterate through each value in the selected values
            //and determine if each value is a number.
            foreach (string value in selectedValues.Split(','))
            {
                //Parse the value to integer.
                int val = Conversion.TryCastInteger(value);

                if (val > 0)
                {
                    values.Add(val);
                }
            }

            return values;
        }

        #endregion

        #region IDisposable

        protected override void Dispose(bool disposing)
        {
            if (disposing && !this.IsDisposed)
            {
                //Dispose(bool): released the grid, the flag control and the hidden field.
                this.gridDataSource = null;
                this.selectedValuesHiddenValue = null;
            }

            base.Dispose(disposing);
        }

        #endregion
    }
}
