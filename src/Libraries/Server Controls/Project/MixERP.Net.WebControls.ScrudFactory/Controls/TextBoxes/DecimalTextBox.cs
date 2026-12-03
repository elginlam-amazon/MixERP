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

namespace MixERP.Net.WebControls.ScrudFactory.Controls.TextBoxes
{
    internal static class ScrudDecimalTextBox
    {
        internal static void AddDecimalTextBox(IList<ScrudFormRow> rows, string resourceClassName, string columnName, string defaultValue, bool isNullable, int maxLength, string domain, string errorCssClass, bool disabled)
        {
            ScrudFieldControl textBox = ScrudTextBox.GetTextBox(columnName + "_textbox", maxLength);
            textBox.ColumnName = columnName;

            string label = ScrudLocalizationHelper.GetResourceString(resourceClassName, columnName);

            ScrudValidator validator = GetDecimalValidator(textBox, domain, errorCssClass);

            textBox.Value = defaultValue;
            textBox.ReadOnly = disabled;
            textBox.CssClass = "decimal";

            if (!isNullable)
            {
                ScrudValidator required = ScrudFactoryHelper.GetRequiredFieldValidator(textBox, errorCssClass);
                ScrudFactoryHelper.AddRow(rows, label + Titles.RequiredFieldIndicator, textBox, validator, required);
                return;
            }

            ScrudFactoryHelper.AddRow(rows, label, textBox, validator);
        }

        private static ScrudValidator GetDecimalValidator(ScrudFieldControl controlToValidate, string domain, string cssClass)
        {
            ScrudValidator validator = new ScrudValidator
            {
                Kind = ScrudValidatorKind.CompareCurrency,
                Id = controlToValidate.Id + "DecimalValidator",
                ErrorMessage = @"<br/>" + Titles.OnlyNumbersAllowed,
                CssClass = cssClass,
                ControlToValidate = controlToValidate.Id,
                EnableClientScript = true,
                SetFocusOnError = true,
                Display = "Dynamic"
            };

            //MixERP strict data type
            if (domain.EndsWith("strict"))
            {
                validator.Operator = ScrudCompareOperator.GreaterThan;
            }
            else
            {
                validator.Operator = ScrudCompareOperator.GreaterThanEqual;
            }

            validator.ValueToCompare = "0";

            return validator;
        }
    }
}
