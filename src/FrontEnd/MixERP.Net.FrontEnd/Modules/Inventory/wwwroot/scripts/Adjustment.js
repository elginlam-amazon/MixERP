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
    Was the inline <script> of Modules/Inventory/Adjustment.ascx.
    The Blazor page renders interactively (the circuit render replaces the prerendered DOM), so the elements are
    looked up when used instead of once at script load, and the $(document).ready body is split in two idempotent
    globals invoked from the page's OnAfterRenderAsync:
      * initInventoryAdjustment()     - first render: loadStores(), the Save button click, then the grid wiring;
      * initInventoryAdjustmentGrid() - after every Show (grid re-bind): createControls() + .number() + blur rules.
    ShowButton_ClientClick() is the Show button's OnClientClick, called by the page through JS interop before the
    server handler (false cancels it, as "return false" cancelled the postback).
*/

var url;
var data;

function ShowButton_ClientClick() {
    var storeSelect = $("#StoreSelect");
    var storeHidden = $("#StoreHidden");

    var selected = storeSelect.getSelectedValue();
    storeHidden.val(selected);

    if (!parseInt2(selected)) {
        return false;
    };

    return true;
};

window.initInventoryAdjustment = function () {
    loadStores();

    $("#SaveButton").off("click.inventoryAdjustment").on("click.inventoryAdjustment", function () {
        saveButton_Click();
    });

    window.initInventoryAdjustmentGrid();
};

window.initInventoryAdjustmentGrid = function () {
    var grid = $("#grid");

    //The grid is rendered only after Show; every bind renders a new table, decorated once.
    if (!grid.length || grid.attr("data-inventory-decorated")) {
        return;
    };

    grid.attr("data-inventory-decorated", "true");

    createControls();

    var actualInputText = grid.find(".actual");
    var differenceInputText = grid.find(".difference");

    actualInputText.number(true, 0, decimalSeparator, thousandSeparator);
    differenceInputText.number(true, 0, decimalSeparator, thousandSeparator);

    actualInputText.blur(function () {
        var quantity = parseInt2($(this).parent().parent().find("td:nth-last-child(3)").html());
        var actual = ($(this).val());

        if (isNullOrWhiteSpace(actual)) {
            $(this).val(quantity);
            actual = quantity;
        }

        if (parseInt2(actual) > quantity) {
            makeDirty($(this).parent());
            return;
        };

        removeDirty($(this).parent());

        $(this).parent().parent().find("td:nth-last-child(1) input").val(quantity - actual);
    });

    differenceInputText.blur(function () {
        var quantity = parseInt2($(this).parent().parent().find("td:nth-last-child(3)").html());
        var difference = parseInt2($(this).val());

        if (difference > quantity) {
            makeDirty($(this).parent());
            return;
        };

        removeDirty($(this).parent());

        $(this).parent().parent().find("td:nth-last-child(2) input").val(quantity - difference);
    });
};

function createControls() {
    var grid = $("#grid");

    var header = String.format("<th>{0}</th><th>{1}</th>", Resources.Titles.Actual(), Resources.Titles.Difference());
    grid.find("thead tr").append(header);

    var rows = grid.find("tbody tr");

    var actual = "<td><input type='text' tabindex='{0}' class='actual' /></td>";
    var difference = "<td><input type='text' tabindex='{0}' class='difference' /></td>";

    rows.each(function () {

        $(this).append(String.format(actual, $(this).index() + 1));
        $(this).append(String.format(difference, $(this).index() + rows.length + 1));
    });
};

function loadStores() {
    var storeSelect = $("#StoreSelect");
    var storeHidden = $("#StoreHidden");

    if (storeSelect.length) {
        url = "/Modules/Inventory/Services/ItemData.asmx/GetStores";
        ajaxDataBind(url, storeSelect, null, storeHidden.val());
    };
};

var MixERP = {
    StockAdjustmentModel: function (itemCode, itemName, quantity, storeName, transferType, unitName) {
        this.ItemCode = itemCode;
        this.ItemName = itemName;
        this.Quantity = quantity;
        this.StoreName = storeName;
        this.TransferType = transferType;
        this.UnitName = unitName;
    }
};

function saveButton_Click() {
    var grid = $("#grid");
    var storeSelect = $("#StoreSelect");

    var valueDate = Date.parseExact($("#ValueDateTextBox").val(), window.shortDateFormat);
    var referenceNumber = $("#ReferenceNumberInputText").val();
    var statementReference = $("#StatementReferenceTextArea").val();

    var models = new Array();

    grid.find("tbody tr").each(function () {
        var itemCode = $(this).find("td:nth-child(2)").html();
        var itemName = $(this).find("td:nth-child(3)").html();
        var quantity = parseInt2($(this).find("td:nth-child(8)").find("input").val());
        var storeName = storeSelect.getSelectedText();
        var transferType = "Credit";
        var unitName = $(this).find("td:nth-child(5)").html();

        if (quantity) {
            models.push(new MixERP.StockAdjustmentModel(itemCode, itemName, quantity, storeName, transferType, unitName));
        };
    });

    if (models.length) {
        var ajaxSave = save(valueDate, referenceNumber, statementReference, models);

        ajaxSave.success(function (msg) {
            var tranId = parseInt2(msg.d);

            if (tranId) {
                window.location = "/Modules/Inventory/Confirmation/Adjustment.mix?TranId=" + tranId;
            };
        });

        ajaxSave.fail(function (xhr) {
            logAjaxErrorMessage(xhr);
        });
    };

};

function save(valueDate, referenceNumber, statementReference, models) {
    url = "/Modules/Inventory/Services/Entry/Adjustment.asmx/Save";

    data = appendParameter("", "valueDate", valueDate);
    data = appendParameter(data, "referenceNumber", referenceNumber);
    data = appendParameter(data, "statementReference", statementReference);
    data = appendParameter(data, "models", JSON.stringify(models));

    data = getData(data);

    return getAjax(url, data);
};
