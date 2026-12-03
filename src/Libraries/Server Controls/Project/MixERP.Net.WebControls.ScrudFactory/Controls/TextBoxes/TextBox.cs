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
    internal static class ScrudTextBox
    {
        internal static void AddTextBox(IList<ScrudFormRow> rows, string resourceClassName, string columnName, string dataType, string defaultValue, bool isNullable, int maxLength, string errorCssClass, bool disabled)
        {
            if (rows == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(columnName))
            {
                return;
            }

            bool isPasswordField = columnName.ToUpperInvariant().Contains("PASSWORD");

            if (isPasswordField && disabled)
            {
                defaultValue = "fake-password";
            }

            ScrudFieldControl textBox = GetTextBox(columnName + "_textbox", maxLength);
            textBox.ColumnName = columnName;
            textBox.DataType = dataType;

            string label = ScrudLocalizationHelper.GetResourceString(resourceClassName, columnName);


            if (dataType.ToUpperInvariant().Equals("COLOR"))
            {
                textBox.CssClass = "color";
            }

            if (isPasswordField)
            {
                textBox.InputType = "password";
            }

            if (disabled && !isPasswordField)
            {
                textBox.ReadOnly = true;
            }

            textBox.Value = defaultValue;


            if (!isNullable)
            {
                ScrudValidator required = ScrudFactoryHelper.GetRequiredFieldValidator(textBox, errorCssClass);
                ScrudFactoryHelper.AddRow(rows, label + Titles.RequiredFieldIndicator, textBox, required);
                return;
            }

            ScrudFactoryHelper.AddRow(rows, label, textBox);
        }

        internal static ScrudFieldControl GetTextBox(string id, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            //The id is static (ClientIDMode.Static).
            ScrudFieldControl textBox = new ScrudFieldControl(ScrudFieldKind.TextBox)
            {
                Id = id
            };

            if (maxLength > 0)
            {
                textBox.MaxLength = maxLength;
            }


            return textBox;
        }
    }
}
