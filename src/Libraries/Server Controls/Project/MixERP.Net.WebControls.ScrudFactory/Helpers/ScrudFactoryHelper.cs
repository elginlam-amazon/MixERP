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
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.ScrudFactory.Controls;
using MixERP.Net.WebControls.ScrudFactory.Controls.ListControls;
using MixERP.Net.WebControls.ScrudFactory.Controls.TextBoxes;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MixERP.Net.WebControls.ScrudFactory.Helpers
{
    internal static class ScrudFactoryHelper
    {
        /// <summary>
        ///     Adds a foreign-key row: the label cell, then the control cell holding a nested
        ///     <c>&lt;table role="item-selector-table" style="width:100%;border-collapse:collapse;"&gt;</c> with the
        ///     DropDownList (+ required validator) cell and the item selector cell (width:24px when an anchor exists).
        /// </summary>
        internal static void AddDropDownList(IList<ScrudFormRow> rows, string label, ScrudFieldControl dropDownList, ScrudItemSelectorAnchor itemSelectorAnchor, ScrudValidator required)
        {
            if (rows == null)
            {
                return;
            }

            if (dropDownList == null)
            {
                return;
            }

            ScrudFormRow newRow = new ScrudFormRow
            {
                LabelHtml = string.Format(Thread.CurrentThread.CurrentCulture, "<label for='{0}'>{1}</label>", dropDownList.Id, label),
                LabelForId = dropDownList.Id,
                IsDropDownRow = true
            };

            newRow.Controls.Add(dropDownList);
            newRow.Items.Add(dropDownList);

            if (required != null)
            {
                AttachValidator(dropDownList, required);
                newRow.Items.Add(required);
            }

            if (itemSelectorAnchor != null)
            {
                newRow.ItemSelectorAnchor = itemSelectorAnchor;
                newRow.ItemSelectorCellStyle = "width:24px;";
            }

            rows.Add(newRow);
        }

        internal static void AddField(string catalog, IList<ScrudFormRow> rows, string resourceClassName, string itemSelectorPath, string columnName, string defaultValue, bool isSerial, bool isNullable, string dataType, string domain, int maxLength, string parentTableSchema, string parentTable, string parentTableColumn, string displayFields, string displayViews, bool useDisplayFieldAsParent, string selectedValues, string errorCssClass, bool disabled, ClientPageRegistry registry)
        {
            if (isSerial)
            {
                disabled = true;
            }

            if (rows == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(columnName))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(parentTableColumn))
            {
                if (ScrudTypes.Strings.Contains(dataType))
                {
                    ScrudTextBox.AddTextBox(rows, resourceClassName, columnName, dataType, defaultValue, isNullable, maxLength, errorCssClass, disabled);
                }

                if (ScrudTypes.Shorts.Contains(dataType) || ScrudTypes.Integers.Contains(dataType) || ScrudTypes.Longs.Contains(dataType))
                {
                    ScrudNumberTextBox.AddNumberTextBox(rows, resourceClassName, columnName, defaultValue, isSerial, isNullable, maxLength, domain, errorCssClass, disabled);
                }

                if (ScrudTypes.Decimals.Contains(dataType))
                {
                    ScrudDecimalTextBox.AddDecimalTextBox(rows, resourceClassName, columnName, defaultValue, isNullable, maxLength, domain, errorCssClass, disabled);
                }

                if (ScrudTypes.Bools.Contains(dataType))
                {
                    ScrudRadioButtonList.AddRadioButtonList(rows, resourceClassName, columnName, isNullable, Titles.Yes + "," + Titles.No, "true,false", defaultValue, errorCssClass, disabled);
                }

                if (ScrudTypes.Dates.Contains(dataType))
                {
                    ScrudDateTextBox.AddDateTextBox(rows, resourceClassName, columnName, defaultValue, isNullable, errorCssClass, disabled, registry);
                }

                if (ScrudTypes.Files.Contains(dataType))
                {
                    ScrudFileUpload.AddFileUpload(rows, resourceClassName, columnName, isNullable, errorCssClass);
                }
            }
            else
            {
                ScrudDropDownList.AddDropDownList(catalog, rows, resourceClassName, itemSelectorPath, columnName, isNullable, parentTableSchema, parentTable, parentTableColumn, defaultValue, displayFields, displayViews, useDisplayFieldAsParent, selectedValues, errorCssClass, disabled);
            }
        }

        /// <summary>
        ///     Adds a row: <c>&lt;td class="label-cell"&gt;&lt;label for='{first control id}'&gt;{label}&lt;/label&gt;&lt;/td&gt;</c>
        ///     and <c>&lt;td class="control-cell"&gt;</c> holding the controls and validators in the given order.
        /// </summary>
        internal static void AddRow(IList<ScrudFormRow> rows, string label, params IScrudRowItem[] controls)
        {
            if (rows == null)
            {
                return;
            }

            if (controls == null)
            {
                return;
            }

            if (controls.Length.Equals(0))
            {
                return;
            }

            string firstId = controls[0] == null ? null : controls[0].Id;

            ScrudFormRow newRow = new ScrudFormRow
            {
                LabelHtml = string.Format(Thread.CurrentThread.CurrentCulture, "<label for='{0}'>{1}</label>", firstId, label),
                LabelForId = firstId
            };

            foreach (IScrudRowItem control in controls)
            {
                if (control != null)
                {
                    ScrudFieldControl field = control as ScrudFieldControl;

                    if (field != null)
                    {
                        newRow.Controls.Add(field);
                    }

                    newRow.Items.Add(control);
                }
            }

            //Attach each validator to the control it validates (ControlToValidate), so that it can be
            //evaluated against that control's value on change and on submit.
            foreach (ScrudValidator validator in newRow.Items.OfType<ScrudValidator>())
            {
                ScrudFieldControl target = newRow.Controls.FirstOrDefault(c => c.Id == validator.ControlToValidate);

                if (target != null)
                {
                    AttachValidator(target, validator);
                }
            }

            rows.Add(newRow);
        }

        internal static ScrudValidator GetRequiredFieldValidator(ScrudFieldControl controlToValidate, string cssClass)
        {
            if (controlToValidate == null)
            {
                return null;
            }

            ScrudValidator validator = new ScrudValidator
            {
                Kind = ScrudValidatorKind.Required,
                Id = controlToValidate.Id + "RequiredValidator",
                ErrorMessage = @"<br/>" + Titles.RequiredField,
                CssClass = cssClass,
                ControlToValidate = controlToValidate.Id,
                EnableClientScript = true,
                SetFocusOnError = true,
                Display = "Dynamic"
            };

            return validator;
        }

        private static void AttachValidator(ScrudFieldControl control, ScrudValidator validator)
        {
            if (!control.Validators.Contains(validator))
            {
                control.Validators.Add(validator);
            }
        }
    }
}
