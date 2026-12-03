/*jshint -W098*/
/*global createFlaggedRows, getSelectedCheckBoxItemIds, printGridView, Resources, toogleSelection, parseFloat2, showWindow, now, user, office*/

var transactionGridView = $("#TransactionGridView");
var printButton = $("#PrintButton");

/*
Binds the print button, the flag colours, the preview buttons and the row selection of the current DOM. It runs on
document ready and again after the Blazor component re-renders the grid (the WebForms postback re-ran the whole
script). The handlers use the ".tvf" namespace so that a re-run never binds them twice.
*/
var transactionViewInit = function () {
    transactionGridView = $("#TransactionGridView");
    printButton = $("#PrintButton");

    printButton.off('click.tvf').on('click.tvf', function () {
        var templatePath = "/Reports/Print.html";
        var headerPath = "/Reports/Assets/Header.aspx";
        var title = $("h1").html();
        var targetControlId = "TransactionGridView";
        var date = now;
        var windowName = "Journal";
        var offsetFirst = 2;
        var offsetLast = 2;

        printGridView(templatePath, headerPath, title, targetControlId, date, user, office, windowName, offsetFirst, offsetLast);
    });

    updateFlagColor();
    updatePreviewButtons();

    transactionGridView.find('tr').off('click.tvf').on('click.tvf', function () {
        var checkBox = $(this).find('td input:checkbox');
        toogleSelection(checkBox);
    });

    /*
    The Blazor component renders a new #TransactionGridView table on every bind. Host scripts that cached the grid
    element (e.g. VoucherVerification) must look it up again when this event fires, or use delegated handlers.
    */
    $(document).trigger('transactionview:rebound', [transactionGridView]);
};

$(document).ready(function () {
    transactionViewInit();
});

var updateFlagColor = function () {
    var grid = $("#TransactionGridView");
    createFlaggedRows(grid);
};

var updatePreviewButtons = function () {
    var grid = $("#TransactionGridView");

    grid.find("tbody tr").each(function () {
        var row = $(this);
        var book = row.find("td:nth-child(5)").html();
        var glReportIcon = row.find("td:first-child").find(".icon.print");
        var icon = row.find("td:first-child").find(".icon.grid.layout");
        if (!
     (book.substring(0, 5).toLowerCase() === "sales"
         || book.substring(0, 8).toLowerCase() === "purchase")) {
            icon.hide();
        }
        if (book.substring(0, 9).toLowerCase() === "inventory" || book.toLowerCase() === "opening.inventory") {
            icon.show();
            glReportIcon.hide();
        }
        if (book.substring(0, 16).toLowerCase() === "purchase.payment" || book.substring(0, 13).toLowerCase() === "sales.receipt") {
            icon.hide();
        }
    });
};

var getSelectedItems = function () {
    transactionGridView = $("#TransactionGridView");

    //Set the position of the column which contains the checkbox.
    var checkBoxColumnPosition = "2";

    //Set the position of the column which contains id.
    var idColumnPosition = "3";

    var selection = getSelectedCheckBoxItemIds(checkBoxColumnPosition, idColumnPosition, transactionGridView);

    if (selection.length > 0) {
        $("#SelectedValuesHidden").val(selection.join(','));
        return true;
    } else {
        $.notify(Resources.Titles.NothingSelected(), "error");
        return false;
    }
};

// The host renders <base href="/">, so bare relative URLs would resolve against the site root.
// Resolve them against the current page's folder (e.g. /Modules/Finance/), as WebForms did.
function resolvePageRelativeUrl(path) {
    var pathName = window.location.pathname;
    return pathName.substring(0, pathName.lastIndexOf("/") + 1) + path;
};

function showCheckList(element) {
    var current = parseFloat2($(element).parent().parent().find("td:nth-child(3)").html());
    var url = resolvePageRelativeUrl("Confirmation/JournalVoucher.mix?TranId=" + current);

    window.location = url;
};

function showPreview(element) {
    var current = parseFloat2($(element).parent().parent().find("td:nth-child(3)").html());
    showWindow(resolvePageRelativeUrl('Reports/GLAdviceReport.mix?TranId=' + current));
    return false;
};

function showStockDetail(element) {
    var current = parseFloat2($(element).parent().parent().find("td:nth-child(3)").html());
    showWindow(resolvePageRelativeUrl('Reports/StockTransactionReport.mix?TranId=' + current));
    return false;
};
