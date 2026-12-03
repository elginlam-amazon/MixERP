/*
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
along with MixERP.  If not, see <http://www.gnu.org/licenses />.
*/

/* Moved verbatim from the inline <script> of Setup/CUOM.ascx (Setup/CUOM.razor loads this file).
   Global: Scrud.js scrudClientValidation() calls scrudCustomValidator() when it is defined.
   The dropdowns are looked up at call time, so the function works after every Scrud re-render. */
function scrudCustomValidator() {
    var baseUnitIdDropdownlist = $("#base_unit_id_dropdownlist");
    var compareUnitIdDropdownlist = $("#compare_unit_id_dropdownlist");

    var baseUnit = parseInt2(baseUnitIdDropdownlist.getSelectedValue());
    var compareUnit = parseInt2(compareUnitIdDropdownlist.getSelectedValue());

    if (baseUnit === compareUnit) {
        displayMessage(Resources.Errors.CompoundUnitOfMeasureErrorMessage());
        return false;
    };
    return true;
};
