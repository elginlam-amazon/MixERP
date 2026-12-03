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
    Was the inline <script> of Modules/Inventory/Entry/TransferDelivery.ascx.
    The $(document).ready body is now the global initInventoryTransferDelivery(), invoked by the Blazor page from
    OnAfterRenderAsync(firstRender) (the interactive render replaces the prerendered FormView markup). It waits until
    FormView.js has (re)bound its transferGridView global to the rendered #TransferGridView, because appendToTable()
    (FormView.js) inserts the rows through that global. The items are loaded once per rendered grid.
    StockAdjustmentFactory_FormvView_SaveButton_Callback() is called by FormView.js after its own validation.
*/

window.initInventoryTransferDelivery = function () {
    var attempts = 0;

    var run = function () {
        var grid = $("#TransferGridView");

        if (!grid.length) {
            return;
        };

        var formViewReady = typeof appendToTable === "function" &&
            typeof transferGridView !== "undefined" &&
            transferGridView.length &&
            document.body.contains(transferGridView[0]);

        if (!formViewReady) {
            attempts++;

            if (attempts < 200) {
                window.setTimeout(run, 50);
            };

            return;
        };

        if (grid.attr("data-inventory-model-loaded")) {
            return;
        };

        grid.attr("data-inventory-model-loaded", "true");

        grid.addClass("loading");
        var requestId = parseFloat(getQueryStringByName("RequestId") || 0);

        if (!requestId) {
            return;
        };


        var ajaxGetModel = GetModel(requestId);

        ajaxGetModel.success(function (msg) {
            loadModel(msg.d);
        });

        ajaxGetModel.fail(function (xhr) {
            logAjaxErrorMessage(xhr);
        });
    };

    run();
};

function loadModel(models) {

    for (var i = 0; i < models.length; i++) {
        var storeName = models[i].StoreName;
        var itemCode = models[i].ItemCode;
        var itemName = models[i].ItemName;
        var unitName = models[i].UnitName;
        var quantity = models[i].Quantity;

        appendToTable("Cr", storeName, itemCode, itemName, unitName, quantity);
    };

    $("#TransferGridView").removeClass("loading");
};

function GetModel(requestId) {
    url = "/Modules/Inventory/Services/Entry/TransferDelivery.asmx/GetModel";

    data = appendParameter("", "requestId", requestId);

    data = getData(data);
    return getAjax(url, data);
};


function StockAdjustmentFactory_FormvView_SaveButton_Callback() {
    var valueDate = Date.parseExact(valueDateTextBox.val(), window.shortDateFormat);
    var referenceNumber = referenceNumberInputText.val();
    var statementReference = statementReferenceTextArea.val();
    var requestId = parseFloat(getQueryStringByName("RequestId") || 0);
    var sourceStoreId = parseFloat($("#SourceStoreSelect").val() || 0);
    var shipperId = parseFloat($("#ShippingCompanySelect").val() || 0);


    if (!requestId) {
        displayMessage(Resources.Warnings.InvalidRequestId(), "error");
        return;
    };

    if (!sourceStoreId) {
        displayMessage(Resources.Warnings.InvalidStore(), "error");
        makeDirty($("#SourceStoreSelect"));
        return;
    };

    if (!shipperId) {
        displayMessage(Resources.Warnings.InvalidShippingCompany(), "error");
        makeDirty($("#ShippingCompanySelect"));
        return;
    };


    var tableData = tableToJSON(transferGridView);

    var ajaxSaveDelivery = SaveDelivery(valueDate, referenceNumber, statementReference, requestId, sourceStoreId, shipperId, tableData);

    ajaxSaveDelivery.success(function (msg) {
        var id = msg.d;
        window.location = "/Modules/Inventory/Confirmation/TransferDelivery.mix?TranId=" + id;
    });

    ajaxSaveDelivery.fail(function (xhr) {
        logAjaxErrorMessage(xhr);
    });
};

function SaveDelivery(valueDate, referenceNumber, statementReference, requestId, sourceStoreId, shipperId, tableData) {

    url = "/Modules/Inventory/Services/Entry/TransferDelivery.asmx/Save";

    data = appendParameter("", "valueDate", valueDate);
    data = appendParameter(data, "referenceNumber", referenceNumber);
    data = appendParameter(data, "statementReference", statementReference);
    data = appendParameter(data, "requestId", requestId);
    data = appendParameter(data, "sourceStoreId", sourceStoreId);
    data = appendParameter(data, "shipperId", shipperId);
    data = appendParameter(data, "data", tableData);
    data = getData(data);
    return getAjax(url, data);
};
