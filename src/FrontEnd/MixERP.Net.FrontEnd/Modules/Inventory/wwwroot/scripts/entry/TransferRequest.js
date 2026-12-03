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

/*
    Was the inline <script> of Modules/Inventory/Entry/TransferRequest.ascx. FormView.js (StockAdjustmentFactory) calls the
    global StockAdjustmentFactory_FormvView_SaveButton_Callback() after its own validation. valueDateTextBox,
    referenceNumberInputText, statementReferenceTextArea and transferGridView are the FormView.js globals (re-assigned
    every time FormView.js runs, so they always point at the rendered form).
*/

function StockAdjustmentFactory_FormvView_SaveButton_Callback() {
    var valueDate = Date.parseExact(valueDateTextBox.val(), window.shortDateFormat);
    var referenceNumber = referenceNumberInputText.val();
    var statementReference = statementReferenceTextArea.val();
    var tableData = tableToJSON(transferGridView);

    var ajaxSaveTransfer = SaveTransfer(valueDate, referenceNumber, statementReference, tableData);

    ajaxSaveTransfer.success(function (msg) {
        var id = msg.d;
        window.location = "/Modules/Inventory/Confirmation/TransferRequest.mix?TranId=" + id;
    });

    ajaxSaveTransfer.fail(function (xhr) {
        logAjaxErrorMessage(xhr);
    });
};

function SaveTransfer(valueDate, referenceNumber, statementReference, tableData) {

    url = "/Modules/Inventory/Services/Entry/TransferRequest.asmx/Save";

    data = appendParameter("", "valueDate", valueDate);
    data = appendParameter(data, "referenceNumber", referenceNumber);
    data = appendParameter(data, "statementReference", statementReference);
    data = appendParameter(data, "data", tableData);
    data = getData(data);
    return getAjax(url, data);
};
