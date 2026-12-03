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
using System;
using System.Collections.Generic;

namespace MixERP.Net.WebControls.ScrudFactory.Controls.TextBoxes
{
    internal static class ScrudNumberTextBox
    {
        internal static void AddNumberTextBox(IList<ScrudFormRow> rows, string resourceClassName, string columnName, string defaultValue, bool isSerial, bool isNullable, int maxLength, string domain, string errorCssClass, bool disabled)
        {
            if (rows == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(columnName))
            {
                return;
            }

            ScrudFieldControl textBox = ScrudTextBox.GetTextBox(columnName + "_textbox", maxLength);
            textBox.ColumnName = columnName;

            ScrudValidator numberValidator = GetNumberValidator(textBox, domain, errorCssClass);
            string label = ScrudLocalizationHelper.GetResourceString(resourceClassName, columnName);

            if (!string.IsNullOrWhiteSpace(defaultValue))
            {
                if (!defaultValue.StartsWith("nextVal", StringComparison.OrdinalIgnoreCase))
                {
                    textBox.Value = defaultValue;
                }
            }

            textBox.ReadOnly = disabled;

            if (isSerial)
            {
                textBox.ReadOnly = true;
            }
            else
            {
                if (!isNullable)
                {
                    ScrudValidator required = ScrudFactoryHelper.GetRequiredFieldValidator(textBox, errorCssClass);
                    ScrudFactoryHelper.AddRow(rows, label + Titles.RequiredFieldIndicator, textBox, numberValidator, required);
                    return;
                }
            }

            ScrudFactoryHelper.AddRow(rows, label, textBox, numberValidator);
        }


        private static ScrudValidator GetNumberValidator(ScrudFieldControl controlToValidate, string domain, string cssClass)
        {
            ScrudValidator validator = new ScrudValidator
            {
                Kind = ScrudValidatorKind.CompareInteger,
                Id = controlToValidate.Id + "NumberValidator",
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
