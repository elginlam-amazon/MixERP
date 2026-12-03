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
    Blazor interop helper of the Inventory pages. A WebForms postback always carried the current value of every
    input (hidden fields written by jQuery, the jQuery UI date pickers). jQuery does not raise the native events Blazor
    binds to, so the server handlers read the current values through this function at event time.
    Returns one value per id (null when the element does not exist).
*/
window.mixerpInventoryReadValues = function (ids) {
    var values = [];

    for (var i = 0; i < ids.length; i++) {
        var element = document.getElementById(ids[i]);
        values.push(element ? element.value : null);
    };

    return values;
};
