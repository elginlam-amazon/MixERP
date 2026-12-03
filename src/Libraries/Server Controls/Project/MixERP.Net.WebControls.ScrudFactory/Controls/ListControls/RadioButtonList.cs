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

using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.ScrudFactory.Helpers;
using System.Collections.Generic;

namespace MixERP.Net.WebControls.ScrudFactory.Controls.ListControls
{
    internal static class ScrudRadioButtonList
    {
        internal static void AddRadioButtonList(IList<ScrudFormRow> rows, string resourceClassName, string columnName, bool isNullable, string keys, string values, string selectedValue, string errorCssClass, bool disabled)
        {
            if (rows == null)
            {
                return;
            }

            ScrudFieldControl radioButtonList = GetRadioButtonList(columnName + "_radiobuttonlist", keys, values, selectedValue);
            radioButtonList.ColumnName = columnName;

            string label = ScrudLocalizationHelper.GetResourceString(resourceClassName, columnName);

            //Enabled = !disabled
            radioButtonList.Disabled = disabled;

            if (!isNullable)
            {
                ScrudValidator required = ScrudFactoryHelper.GetRequiredFieldValidator(radioButtonList, errorCssClass);
                ScrudFactoryHelper.AddRow(rows, label + Titles.RequiredFieldIndicator, radioButtonList, required);
                return;
            }

            ScrudFactoryHelper.AddRow(rows, label, radioButtonList);
        }

        /// <summary>
        ///     A static-id RadioButtonList with RepeatDirection.Horizontal: rendered by ScrudFieldTable as
        ///     <c>&lt;table id&gt;&lt;tr&gt;&lt;td&gt;&lt;input id="{id}_{i}" type="radio" name="{id}" value&gt;&lt;label for="{id}_{i}"&gt;text&lt;/label&gt;&lt;/td&gt;...</c>.
        /// </summary>
        private static ScrudFieldControl GetRadioButtonList(string id, string keys, string values, string selectedValues)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            ScrudFieldControl list = new ScrudFieldControl(ScrudFieldKind.RadioButtonList)
            {
                Id = id
            };

            Helper.AddListItems(list.Items, keys, values, selectedValues, false);

            return list;
        }
    }
}
