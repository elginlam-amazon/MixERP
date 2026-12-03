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

using MixERP.Net.Common;
using MixERP.Net.Common.jQueryHelper;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.ScrudFactory.Helpers;
using System;
using System.Collections.Generic;

namespace MixERP.Net.WebControls.ScrudFactory.Controls.TextBoxes
{
    internal static class ScrudDateTextBox
    {
        public static string GetLocalizedDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            DateTime date = Conversion.TryCastDate(value);

            if (date.Date == date)
            {
                return date.ToString("d");
            }

            return date.ToString("f");
        }

        /// <param name="registry">
        ///     The client page registry of the hosting page. The original passed a null page (resolved
        ///     from the current request); the registry is now passed down from ScrudForm through AddField.
        /// </param>
        internal static void AddDateTextBox(IList<ScrudFormRow> rows, string resourceClassName, string columnName, string defaultValue, bool isNullable, string validatorCssClass, bool disabled, ClientPageRegistry registry)
        {
            if (rows == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(columnName))
            {
                return;
            }

            string id = columnName + "_textbox";

            ScrudFieldControl textBox = ScrudTextBox.GetTextBox(id, 100);
            textBox.ColumnName = columnName;

            jQueryUI.AddjQueryUIDatePicker(registry, id, null, null);

            string label = ScrudLocalizationHelper.GetResourceString(resourceClassName, columnName);

            textBox.Value = GetLocalizedDate(defaultValue);
            textBox.ReadOnly = disabled;
            textBox.CssClass = "date";

            ScrudValidator dateValidator = GetDateValidator(textBox, validatorCssClass);

            if (!isNullable)
            {
                ScrudValidator required = ScrudFactoryHelper.GetRequiredFieldValidator(textBox, validatorCssClass);
                ScrudFactoryHelper.AddRow(rows, label + Titles.RequiredFieldIndicator, textBox, dateValidator, required);
                return;
            }

            ScrudFactoryHelper.AddRow(rows, label, textBox, dateValidator);
        }

        private static ScrudValidator GetDateValidator(ScrudFieldControl controlToValidate, string cssClass)
        {
            if (controlToValidate == null)
            {
                return null;
            }

            ScrudValidator validator = new ScrudValidator
            {
                Kind = ScrudValidatorKind.CompareDate,
                Id = controlToValidate.Id + "CompareValidator",
                ErrorMessage = @"<br/>" + Titles.InvalidDate,
                CssClass = cssClass,
                ControlToValidate = controlToValidate.Id,
                EnableClientScript = true,
                SetFocusOnError = true,
                Display = "Dynamic",
                Operator = ScrudCompareOperator.DataTypeCheck
            };

            return validator;
        }
    }
}
