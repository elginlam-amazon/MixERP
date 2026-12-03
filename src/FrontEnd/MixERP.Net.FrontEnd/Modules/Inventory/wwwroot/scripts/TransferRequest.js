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
    Was Modules/Inventory/Scripts/TransferRequest.js (loaded by TransferRequest, TransferAcknowledgement,
    TransferAuthorization and TransferDelivery). The $(window).load body is now the idempotent global
    initTransferRequestGrid(): call it after every render that rebuilds #TransferRequestGridView
    (IJSRuntime.InvokeVoidAsync("initTransferRequestGrid") from OnAfterRenderAsync). The header and each row are
    decorated once (marked with data-inventory-decorated), so repeated calls do not add the columns twice.
    URLs are absolute because the host uses <base href="/">. The pages may still set window.checkListUrlOverride /
    window.reportUrlOverride before calling it.
*/

/*jshint -W032 */

var inventoryTransferRequestGetSelectedItems = function () {
    //Get the grid instance.
    var grid = $("#TransferRequestGridView");

    //Set the position of the column which contains the checkbox.
    var checkBoxColumnPosition = "2";

    //Set the position of the column which contains id.
    var idColumnPosition = "3";

    var selection = getSelectedCheckBoxItemIds(checkBoxColumnPosition, idColumnPosition, grid);

    if (selection.length > 0) {
        $("#SelectedValuesHidden").val(selection.join(','));
        return true;
    } else {
        $.notify(Resources.Titles.NothingSelected(), "error");
        return false;
    }
};

var getSelectedItems = inventoryTransferRequestGetSelectedItems;

window.initTransferRequestGrid = function () {
    //This page's selection reader wins over one left by another module script after an enhanced navigation.
    window.getSelectedItems = inventoryTransferRequestGetSelectedItems;

    var grid = $("#TransferRequestGridView");

    if (!grid.length) {
        return;
    };

    var header = grid.find("thead tr");
    var rows = grid.find("tbody tr");

    var checkListUrl = "/Modules/Inventory/Confirmation/TransferRequest.mix?TranId=%s";
    var reportUrl = "/Modules/Inventory/Reports/InventoryTransferRequestReport.mix?TranId=%1$s";

    if (window.checkListUrlOverride) {
        checkListUrl = window.checkListUrlOverride;
    };

    if (window.reportUrlOverride) {
        reportUrl = window.reportUrlOverride;
    };

    var iconTemplate = "<a href=\"" + checkListUrl + "\" title=\"%s\">" +
                            "<i class=\"list icon\"></i>" +
                        "</a>" +
                        "<a href=\"javascript:void(0);\" title=\"%s\" onclick=\"showWindow('" + reportUrl + "');\">" +
                            "<i class=\"print icon\"></i>" +
                        "</a>" +
                        "<a href=\"javascript:void(0);\" title=\"%s\" onclick=\"window.scroll(0);\">" +
                            "<i class=\"arrow up icon\"></i>" +
                        "</a>";

    if (header.length) {
        header.each(function () {
            var headerRow = $(this);

            if (headerRow.attr("data-inventory-decorated")) {
                return;
            };

            headerRow.attr("data-inventory-decorated", "true");
            headerRow.prepend("<th>" + Resources.Titles.Actions() + "</th><th>" + Resources.Titles.Select() + "</th>");
        });

        rows.each(function () {
            var row = $(this);

            if (row.attr("data-inventory-decorated")) {
                return;
            };

            row.attr("data-inventory-decorated", "true");
            row.prepend("<td></td><td><div class='ui toggle checkbox'><input type='checkbox' /><label></label></div></td>");

            row.click(function () {
                var el = $(this);
                toogleSelection(el.find("input"));
            });

            var iconCell = row.find("td:first-child");
            var tranId = row.find("td:nth-child(3)").html();

            var template = sprintf(iconTemplate, tranId, Resources.Labels.GoToChecklistWindow(), Resources.Titles.Print(), Resources.Labels.GoToTop());

            iconCell.html(template);
        });
    };

    createFlaggedRows(grid);
};
