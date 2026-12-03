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

/*jshint -W032 */

/*
    Blazor (interactive server) adaptation: the page is prerendered and then rendered again by the circuit, which
    replaces the prerendered DOM, and every Show / Flag update renders a new #StatementGridView. Therefore no element is
    cached at load: the former variables are lookup functions, the click handlers are delegated to the document, and
    the component calls accountStatementInitialize(true) after its first interactive render and
    accountStatementGridRebound() after each new grid (the WebForms page ran this script again after every postback).
*/

var accountNumberSelect = function () { return $("#AccountNumberSelect"); };
var accountNumberInputText = function () { return $("#AccountNumberInputText"); };
var statementGridView = function () { return $("#StatementGridView"); };
var fromDateTextBox = function () { return $("#FromDateTextBox"); };
var toDateTextBox = function () { return $("#ToDateTextBox"); };
var reconcileModal = function () { return $("#ReconcileModal"); };
var currentBookDateInputText = function () { return $("#CurrentBookDateInputText"); };
var yearInputText = function () { return $("#YearInputText"); };
var monthInputText = function () { return $("#MonthInputText"); };
var dayInputText = function () { return $("#DayInputText"); };
var tranCodeInputText = function () { return $("#TranCodeInputText"); };
var checkBoxColumnPosition = "2";
var bookDateColumnPosition = "5";
var tranCodeColumnPosition = "3";


//The print icons of the statement rows (ActionTemplate).
$(document).on("click", "#StatementGridView .print.icon", function () {
    var selected = $(this).parent().parent().find("td:nth-child(3)").html().trim();
    if (!isNullOrWhiteSpace(selected)) {
        var report = "/Modules/Finance/Reports/GLAdviceReport.mix?TranCode=" + selected;
        showWindow(report);
    };
});

function getSelectedItems() {
    var checkBoxColumnPosition = "2";
    var idColumnPosition = "3";

    var selection = getSelectedCheckBoxItemIds(checkBoxColumnPosition, idColumnPosition, statementGridView());

    if (selection.length > 0) {
        $("#SelectedValuesHidden").val(selection.join(','));
        return true;
    } else {
        $.notify(Resources.Titles.NothingSelected(), "error");
        return false;
    };
};

//Runs on document ready (prerendered page) and, with reinitialize = true, after the first interactive render,
//when the circuit has replaced the prerendered elements (the Semantic UI tabs and the number inputs are bound again).
function accountStatementInitialize(reinitialize) {
    if (reinitialize) {
        var tabItems = $(".tabular .item");

        if (tabItems && tabItems.length > 0) {
            tabItems.tab();
        };

        if (typeof setNumberFormat === "function") {
            setNumberFormat();
        };
    };

    loadAccounts();
    createCascadingPair(accountNumberSelect(), accountNumberInputText());
    createFlaggedRows(statementGridView());
};

//Runs after every new #StatementGridView (Show / Flag update).
function accountStatementGridRebound() {
    createFlaggedRows(statementGridView());
};

$(document).ready(function () {
    accountStatementInitialize(false);
});

function loadAccounts() {
    var selected = accountNumberInputText().val();

    url = "/Modules/Finance/Services/AccountData.asmx/ListAccounts";
    ajaxDataBind(url, accountNumberSelect(), null, selected, accountNumberInputText());
};

$(document).on("click", "#StatementGridView tr", function () {
    var checkBox = $(this).find('td input:checkbox');
    toogleSelection(checkBox);
});

$(document).on("click", "#PrintButton", function () {
    var report = "/Modules/Finance/Reports/AccountStatementReport.mix?AccountNumber={0}&From={1}&To={2}";
    var accountNumber = accountNumberInputText().val();
    var from = Date.parseExact(fromDateTextBox().val(), window.shortDateFormat).toDateString();
    var to = Date.parseExact(toDateTextBox().val(), window.shortDateFormat).toDateString();

    report = String.format(report, accountNumber, from, to);
    showWindow(report);
});

function showReconcileWindow() {
    var selection = getSelectedCheckBoxItemIds(checkBoxColumnPosition, bookDateColumnPosition, statementGridView(), 1)[0];
    var tranCode = getSelectedCheckBoxItemIds(checkBoxColumnPosition, tranCodeColumnPosition, statementGridView(), 1)[0];

    var parsedDate = Date.parseExact(selection, window.shortDateFormat);


    if (parsedDate) {
        var year = parsedDate.getFullYear();
        var month = parsedDate.getMonth() + 1;
        var day = parsedDate.getDate();

        currentBookDateInputText().val(selection);

        yearInputText().val(year);
        monthInputText().val(month);
        dayInputText().val(day);

        tranCodeInputText().val(tranCode);

        reconcileModal().modal("show");
    };

    return false;//Prevent postback
};

function reconcile() {
    var tranCode = tranCodeInputText().val();
    var year = parseInt2(yearInputText().val());
    var month = parseInt2(monthInputText().val());
    var day = parseInt2(dayInputText().val());

    var currentDate = Date.parseExact(currentBookDateInputText().val(), window.shortDateFormat);
    var reconciledDate = new Date(year, month - 1, day);
    //Javascript month begins with 0  ^^^^^^^^^^^

    if (reconciledDate.equals(currentDate)) {
        return;
    };

    url = "/Modules/Finance/Services/Transactions.asmx/Reconcile";
    var data = appendParameter("", "tranCode", tranCode);
    data = appendParameter(data, "year", year);
    data = appendParameter(data, "month", month);
    data = appendParameter(data, "day", day);

    data = getData(data);

    var ajaxReconcile = getAjax(url, data);

    ajaxReconcile.success(function (msg) {
        if (msg.d) {

            var selectedRowIndex = getSelectedRowIndex();

            var target = statementGridView().find("tbody tr:nth-child(" + selectedRowIndex + ")").find("td:nth-child(" + bookDateColumnPosition + ")");

            target.html(reconciledDate.toString(shortDateFormat));
            target.parent().addClass("warning");
            reconcileModal().modal("hide");
        };
    });

    ajaxReconcile.fail(function (xhr) {
        alert(JSON.parse(xhr.responseText).Message);
    });
};


// ReSharper disable once NotAllPathsReturnValue
function getSelectedRowIndex() {
    var index;

    statementGridView().find("tr").each(function (i) {
        var row = $(this);

        //Get the instance of the cell which contains the checkbox.
        var checkBoxContainer = row.select("td:nth-child(" + checkBoxColumnPosition + ")");

        //Get the instance of the checkbox from the container.
        var checkBox = checkBoxContainer.find("input");

        if (checkBox) {
            //Check if the checkbox was selected or checked.
            if (checkBox.prop("checked")) {
                index = i;
                return false;//break;
            };
        };
    });

    return index;
};
