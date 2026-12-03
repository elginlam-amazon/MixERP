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
    Was Modules/Inventory/Scripts/Reports/AccountStatement.js (loaded by Reports/AccountStatement).
    - The selectors are resolved lazily (the Blazor page renders the elements after this file is parsed).
    - The element-bound handlers are delegated document handlers, registered once.
    - window.initInventoryAccountStatement() is the idempotent replacement of the $(document).ready body: call it
      after every render that rebuilds #StatementGridView (IJSRuntime.InvokeVoidAsync from OnAfterRenderAsync).
      The item/store lists and the cascading pair are set up once per #ItemSelect/#StoreSelect element; the
      flagged-row colouring is re-applied to the current grid on every call.
*/

/*jshint -W032 */

var inventoryAccountStatement = {
    itemSelect: function () { return $("#ItemSelect"); },
    storeSelect: function () { return $("#StoreSelect"); },
    itemCodeInputText: function () { return $("#ItemCodeInputText"); },
    statementGridView: function () { return $("#StatementGridView"); },
    fromDateTextBox: function () { return $("#FromDateTextBox"); },
    toDateTextBox: function () { return $("#ToDateTextBox"); },
    storeIdHidden: function () { return $("#StoreIdHidden"); },
    isActive: function () {
        //The delegated handlers only act on the account statement page (#PrintButton exists on other pages too).
        return $("#StatementGridView").length > 0 || $("#ItemCodeInputText").length > 0;
    }
};

var inventoryAccountStatementGetSelectedItems = function () {
    var checkBoxColumnPosition = "2";
    var idColumnPosition = "3";

    var selection = getSelectedCheckBoxItemIds(checkBoxColumnPosition, idColumnPosition, inventoryAccountStatement.statementGridView());

    if (selection.length > 0) {
        $("#SelectedValuesHidden").val(selection.join(','));
        return true;
    } else {
        $.notify(Resources.Titles.NothingSelected(), "error");
        return false;
    }
};

var getSelectedItems = inventoryAccountStatementGetSelectedItems;

function loadItems() {
    var itemCodeInputText = inventoryAccountStatement.itemCodeInputText();
    var selected = itemCodeInputText.val();
    var data = appendParameter("", "tranBook", "Statement");
    data = getData(data);

    var url = "/Modules/Inventory/Services/ItemData.asmx/GetItems";
    ajaxDataBind(url, inventoryAccountStatement.itemSelect(), data, selected, itemCodeInputText, null, "ItemCode", "ItemName");
};


function loadStores() {
    var storeSelect = inventoryAccountStatement.storeSelect();

    if (storeSelect.length) {
        var url = "/Modules/Inventory/Services/ItemData.asmx/GetStores";
        ajaxDataBind(url, storeSelect, null, inventoryAccountStatement.storeIdHidden().val());
    };
};

if (!window.inventoryAccountStatementHandlersBound) {
    window.inventoryAccountStatementHandlersBound = true;

    //The preview icon of a statement row opens the inventory advice of that transaction (TranCode, 3rd column).
    $(document).on("click", "#StatementGridView .print.icon", function () {
        var selected = $(this).parent().parent().find("td:nth-child(3)").html().trim();
        if (!isNullOrWhiteSpace(selected)) {
            var report = "/Modules/Inventory/Reports/InventoryAdvice.mix?TranCode=" + selected;
            showWindow(report);
        };
    });

    $(document).on("blur", "#StoreSelect", function () {
        if (!inventoryAccountStatement.isActive()) {
            return;
        };

        inventoryAccountStatement.storeIdHidden().val(inventoryAccountStatement.storeSelect().getSelectedValue());
    });

    $(document).on("click", "#StatementGridView tr", function () {
        var checkBox = $(this).find('td input:checkbox');
        toogleSelection(checkBox);
    });

    $(document).on("click", "#PrintButton", function () {
        if (!inventoryAccountStatement.isActive()) {
            return;
        };

        var report = "/Modules/Inventory/Reports/AccountStatementReport.mix?ItemCode={0}&StoreId={1}&From={2}&To={3}";
        var itemCode = inventoryAccountStatement.itemCodeInputText().val();
        var storeId = inventoryAccountStatement.storeIdHidden().val();
        var from = Date.parseExact(inventoryAccountStatement.fromDateTextBox().val(), window.shortDateFormat).toDateString();
        var to = Date.parseExact(inventoryAccountStatement.toDateTextBox().val(), window.shortDateFormat).toDateString();


        if (isNullOrWhiteSpace(itemCode)) {
            return;
        };

        if (isNullOrWhiteSpace(storeId)) {
            return;
        };

        report = String.format(report, itemCode, storeId, from, to);
        showWindow(report);
    });
};

window.initInventoryAccountStatement = function () {
    //This page's selection reader wins over one left by another module script after an enhanced navigation.
    window.getSelectedItems = inventoryAccountStatementGetSelectedItems;

    var itemSelect = inventoryAccountStatement.itemSelect();
    var storeSelect = inventoryAccountStatement.storeSelect();

    if (itemSelect.length && !itemSelect.data("inventoryAccountStatementInit")) {
        itemSelect.data("inventoryAccountStatementInit", true);
        loadItems();
        createCascadingPair(itemSelect, inventoryAccountStatement.itemCodeInputText());
    };

    if (storeSelect.length && !storeSelect.data("inventoryAccountStatementInit")) {
        storeSelect.data("inventoryAccountStatementInit", true);
        loadStores();
    };

    //mixerp-core's $(document).ready initialized the Semantic UI tabs (.tabular .item) of the page it found; the
    //statement page can be rendered after that (enhanced navigation / interactive render), so its tabs are set up here.
    $(".tabular .item").each(function () {
        var item = $(this);

        if (!item.data("inventoryAccountStatementTab")) {
            item.data("inventoryAccountStatementTab", true);
            item.tab();
        };
    });

    var statementGridView = inventoryAccountStatement.statementGridView();

    if (statementGridView.length) {
        createFlaggedRows(statementGridView);
    };
};
