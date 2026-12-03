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

using MixERP.Net.Entities.Contracts;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using System;
using System.Text.Encodings.Web;

namespace MixERP.Net.Core.Modules.Sales.Entry
{
    public partial class Receipt : MixERPUserControl, ITransaction
    {
        // The asp:Literal controls of the .ascx (TitleLiteral, TotalDueAmountInBaseCurrencyLiteral, ...).
        private string titleText;
        private string totalDueAmountInBaseCurrencyText;
        private string baseCurrencyText;
        private string receivedCurrencyText;
        private string receivedAmountInaboveCurrencyText;
        private string debitExchangeRateText;
        private string convertedToHomeCurrencyText;
        private string creditExchangeRateText;
        private string convertedToBaseCurrencyText;
        private string finalDueAmountInBaseCurrencyText;
        private string saveText;
        private string receiptTypeText;
        private string costCenterText;
        private string cashRepositoryText;
        private string whichBankText;
        private string postedDateText;
        private string paymentCardText;
        private string merchantFeeText;
        private string customerPaysFeesText;
        private string yesText;
        private string instrumentCodeText;
        private string bankTransactionCodeText;
        private string referenceNumberText;
        private string statementReferenceText;

        public Receipt()
        {
            // .ascx directive OverridePath="/Modules/Sales/Receipt.mix"
            this.OverridePath = "/Modules/Sales/Receipt.mix";
        }

        public string ExchangeRateLocalized()
        {
            return Titles.ExchangeRate;
        }

        public override void OnControlLoad(object sender, EventArgs e)
        {
            // using (PartyControl partyControl = new PartyControl()) { this.Placeholder1.Controls.Add(partyControl); }
            // → <PartyControl /> in the markup (where Placeholder1 was).
            this.InitializeResourceStrings();
        }

        /// <summary>
        ///     The inline <c>var exchangeRateLocalized = "...";</c> block of the .ascx. The value is JavaScript-string
        ///     encoded so a localized text containing quotes cannot break the script.
        /// </summary>
        private string ExchangeRateScript()
        {
            return "<script type=\"text/javascript\">\n        var exchangeRateLocalized = \"" +
                   JavaScriptEncoder.Default.Encode(this.ExchangeRateLocalized() ?? string.Empty) +
                   "\";\n    </script>";
        }

        private void InitializeResourceStrings()
        {
            this.titleText = Titles.SalesReceipt;
            this.totalDueAmountInBaseCurrencyText = Titles.TotalDueAmountInBaseCurrency;
            this.baseCurrencyText = Titles.BaseCurrency;
            this.receivedCurrencyText = Titles.ReceivedCurrency;
            this.receivedAmountInaboveCurrencyText = Titles.ReceivedAmountInaboveCurrency;
            this.debitExchangeRateText = Titles.ExchangeRate;
            this.convertedToHomeCurrencyText = Titles.ConvertedtoHomeCurrency;
            this.creditExchangeRateText = Titles.ExchangeRate;
            this.convertedToBaseCurrencyText = Titles.ConvertedtoBaseCurrency;
            this.finalDueAmountInBaseCurrencyText = Titles.FinalDueAmountinBaseCurrency;
            this.saveText = Titles.Save;
            this.receiptTypeText = Titles.ReceiptType;
            this.costCenterText = Titles.CostCenter;
            this.cashRepositoryText = Titles.CashRepository;
            this.whichBankText = Titles.WhichBank;
            this.postedDateText = Titles.PostedDate;

            this.paymentCardText = Titles.SelectPaymentCard;
            this.merchantFeeText = Titles.MerchantFeeInPercent;
            this.customerPaysFeesText = Titles.CustomerPaysFees;
            this.yesText = Titles.Yes;

            this.instrumentCodeText = Titles.InstrumentCode;
            this.bankTransactionCodeText = Titles.BankTransactionCode;
            this.referenceNumberText = Titles.ReferenceNumber;
            this.statementReferenceText = Titles.StatementReference;
        }
    }
}
