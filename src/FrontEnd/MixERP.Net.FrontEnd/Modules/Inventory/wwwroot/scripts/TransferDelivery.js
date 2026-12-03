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
    Was the inline <script> of Modules/Inventory/TransferDelivery.ascx (loaded before TransferRequest.js).
    The overrides are read by initTransferRequestGrid() (TransferRequest.js); they and the Send target are absolute
    now because the host uses <base href="/">. The Send click is a delegated handler, so it survives the interactive
    render replacing the prerendered buttons.
*/

var checkListUrlOverride = "/Modules/Inventory/Confirmation/TransferDelivery.mix?TranId=%s";
var reportUrlOverride = "/Modules/Inventory/Reports/InventoryTransferDeliveryReport.mix?TranId=%1$s";

$(document).off("click.inventoryTransferDelivery").on("click.inventoryTransferDelivery", "#SendButton", function () {
    getSelectedItems();
    var tranId = parseFloat($("#SelectedValuesHidden").val().split(",")[0] || 0);

    if (!tranId) {
        displayMessage(Resources.Warnings.NothingSelected(), "error");
        return;
    };


    var href = "/Modules/Inventory/Entry/TransferDelivery.mix?RequestId=" + tranId;
    window.location.href = href;

});
