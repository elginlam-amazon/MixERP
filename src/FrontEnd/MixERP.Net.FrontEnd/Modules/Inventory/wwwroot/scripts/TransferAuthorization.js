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
    Was the inline <script> of Modules/Inventory/TransferAuthorization.ascx (loaded after TransferRequest.js).
    The Authorize / Reject clicks are delegated handlers, so they survive the interactive render replacing the
    prerendered buttons.
*/

$(document).off("click.inventoryTransferAuthorization").on("click.inventoryTransferAuthorization", "#AuthorizeButton", function () {
    getSelectedItems();
    var tranId = parseFloat($("#SelectedValuesHidden").val().split(",")[0] || 0);

    if (!tranId) {
        displayMessage(Resources.Warnings.NothingSelected(), "error");
        return;
    };

    var confirmed = confirm(Resources.Questions.AreYouSure());

    if (!confirmed) {
        return;
    };

    var ajaxAuthorize = Authorize(tranId);

    ajaxAuthorize.success(function () {
        window.location = window.location;
    });

    ajaxAuthorize.fail(function (xhr) {
        logAjaxErrorMessage(xhr);
    });

});

function Authorize(tranId) {

    url = "/Modules/Inventory/Services/TransferAuthorization.asmx/Authorize";

    data = appendParameter("", "tranId", tranId);

    data = getData(data);

    return getAjax(url, data);
};

$(document).off("click.inventoryTransferReject").on("click.inventoryTransferReject", "#RejectButton", function () {
    getSelectedItems();
    var tranId = parseFloat($("#SelectedValuesHidden").val().split(",")[0] || 0);

    if (!tranId) {
        displayMessage(Resources.Warnings.NothingSelected(), "error");
        return;
    };

    var confirmed = confirm(Resources.Questions.AreYouSure());

    if (!confirmed) {
        return;
    };

    var ajaxReject = Reject(tranId);

    ajaxReject.success(function () {
        window.location = window.location;
    });

    ajaxReject.fail(function (xhr) {
        logAjaxErrorMessage(xhr);
    });

});

function Reject(tranId) {

    url = "/Modules/Inventory/Services/TransferAuthorization.asmx/Reject";

    data = appendParameter("", "tranId", tranId);

    data = getData(data);

    return getAjax(url, data);
};
