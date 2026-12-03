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

// Form field models that replace the WebForms control tree (HtmlTable / HtmlTableRow /
// TextBox / DropDownList / RadioButtonList / FileUpload / HtmlAnchor and the Required /
// Compare / RegularExpression validators) built by ScrudFactoryHelper and the
// Controls/* builders. They are rendered by Controls/ScrudFieldTable.razor.
//
// NOTE: the types are public (not internal, as planned) only because Razor components are
// always generated as public classes, and ScrudFieldTable's [Parameter]s expose these types
// (an internal parameter type on a public component is CS0053). They are not part of the
// consumer-facing API and are hidden from IntelliSense.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace MixERP.Net.WebControls.ScrudFactory.Controls
{
    /// <summary>The kind of WebForms control a <see cref="ScrudFieldControl" /> replaces.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public enum ScrudFieldKind
    {
        /// <summary>WebForms TextBox</summary>
        TextBox,

        /// <summary>WebForms DropDownList</summary>
        DropDownList,

        /// <summary>WebForms RadioButtonList</summary>
        RadioButtonList,

        /// <summary>WebForms FileUpload</summary>
        FileUpload
    }

    /// <summary>The kind of WebForms validator a <see cref="ScrudValidator" /> replaces.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public enum ScrudValidatorKind
    {
        /// <summary>RequiredFieldValidator</summary>
        Required,

        /// <summary>CompareValidator, Type = ValidationDataType.Date</summary>
        CompareDate,

        /// <summary>CompareValidator, Type = ValidationDataType.Currency</summary>
        CompareCurrency,

        /// <summary>CompareValidator, Type = ValidationDataType.Integer</summary>
        CompareInteger,

        /// <summary>RegularExpressionValidator</summary>
        Regex
    }

    /// <summary>The subset of the WebForms ValidationCompareOperator used by ScrudFactory.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public enum ScrudCompareOperator
    {
        DataTypeCheck,
        GreaterThan,
        GreaterThanEqual
    }

    /// <summary>Something that can be placed in the control cell of a form row (a field or a validator span).</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public interface IScrudRowItem
    {
        string Id { get; }
    }

    /// <summary>Replaces WebForms ListItem.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ScrudListItem
    {
        public ScrudListItem()
        {
        }

        public ScrudListItem(string text, string value)
        {
            this.Text = text;
            this.Value = value;
        }

        public string Text { get; set; }
        public string Value { get; set; }
        public bool Selected { get; set; }
    }

    /// <summary>
    ///     Replaces WebForms ListItemCollection together with the selection
    ///     semantics of ListControl (SelectedIndex / SelectedValue / ClearSelection) and the
    ///     DropDownList rule that the first item is selected when nothing else is.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ScrudListItemCollection : Collection<ScrudListItem>
    {
        private string cachedSelectedValue;

        /// <summary>
        ///     True for a DropDownList: like DropDownList.SelectedIndex, the first item counts as
        ///     selected when no item is explicitly selected.
        /// </summary>
        public bool ForceSelection { get; set; }

        /// <summary>
        ///     The value assigned to <see cref="SelectedValue" /> while the list had no items
        ///     (ListControl.cachedSelectedValue). As in WebForms it is only kept, never applied
        ///     outside data binding.
        /// </summary>
        public string CachedSelectedValue
        {
            get { return this.cachedSelectedValue; }
        }

        public int SelectedIndex
        {
            get
            {
                for (int i = 0; i < this.Count; i++)
                {
                    if (this[i].Selected)
                    {
                        return i;
                    }
                }

                if (this.ForceSelection && this.Count > 0)
                {
                    return 0;
                }

                return -1;
            }
        }

        public ScrudListItem SelectedItem
        {
            get
            {
                int index = this.SelectedIndex;
                return index >= 0 ? this[index] : null;
            }
        }

        /// <summary>
        ///     ListControl.SelectedValue semantics: the getter returns the selected item's value or
        ///     an empty string. The setter selects the item with the given value; when items exist and
        ///     none has that value it throws <see cref="ArgumentOutOfRangeException" />; when the list
        ///     is empty the value is cached.
        /// </summary>
        public string SelectedValue
        {
            get
            {
                ScrudListItem item = this.SelectedItem;
                return item == null ? string.Empty : item.Value;
            }
            set
            {
                if (this.Count != 0)
                {
                    if (value == null)
                    {
                        this.ClearSelection();
                        return;
                    }

                    ScrudListItem item = this.FindByValue(value);

                    if (item == null)
                    {
                        throw new ArgumentOutOfRangeException(nameof(value), value,
                            "'SelectedValue' has a value which is invalid because it does not exist in the list of items.");
                    }

                    this.ClearSelection();
                    item.Selected = true;
                    return;
                }

                this.cachedSelectedValue = value;
            }
        }

        public void ClearSelection()
        {
            foreach (ScrudListItem item in this)
            {
                item.Selected = false;
            }
        }

        public ScrudListItem FindByText(string text)
        {
            return this.FirstOrDefault(item => string.Equals(item.Text, text, StringComparison.Ordinal));
        }

        public ScrudListItem FindByValue(string value)
        {
            return this.FirstOrDefault(item => string.Equals(item.Value, value, StringComparison.Ordinal));
        }
    }

    /// <summary>Replaces the item selector HtmlAnchor rendered beside a foreign-key DropDownList.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ScrudItemSelectorAnchor
    {
        public string CssClass { get; set; }
        public string Role { get; set; }
        public string TabIndex { get; set; }
        public string DataTitle { get; set; }
        public string Href { get; set; }
        public string Style { get; set; }
    }

    /// <summary>
    ///     Replaces the WebForms RequiredFieldValidator, CompareValidator and RegularExpressionValidator
    ///     (Display = Dynamic, EnableClientScript = true) with the same server-side semantics.
    ///     Rendered as <c>&lt;span id class style="display:none;"&gt;message&lt;/span&gt;</c> while valid
    ///     and without <c>display:none</c> when invalid.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ScrudValidator : IScrudRowItem
    {
        public ScrudValidator()
        {
            this.IsValid = true;
            this.Display = "Dynamic";
            this.EnableClientScript = true;
            this.InitialValue = string.Empty;
        }

        public ScrudValidatorKind Kind { get; set; }
        public string Id { get; set; }
        public string CssClass { get; set; }

        /// <summary>The error message (markup, e.g. <c>&lt;br/&gt;Required field</c>), rendered unencoded like WebForms.</summary>
        public string ErrorMessage { get; set; }

        public string ControlToValidate { get; set; }
        public ScrudCompareOperator Operator { get; set; }
        public string ValueToCompare { get; set; }
        public string ValidationExpression { get; set; }
        public bool SetFocusOnError { get; set; }
        public bool EnableClientScript { get; set; }

        /// <summary>Always "Dynamic" (ValidatorDisplay.Dynamic): hidden with display:none while valid.</summary>
        public string Display { get; set; }

        /// <summary>RequiredFieldValidator.InitialValue (empty string).</summary>
        public string InitialValue { get; set; }

        public bool IsValid { get; set; }

        /// <summary>The inline style of the rendered span.</summary>
        public string Style
        {
            get { return this.IsValid ? "display:none;" : null; }
        }

        /// <summary>Evaluates the validator against the control value and stores the outcome in <see cref="IsValid" />.</summary>
        public bool Validate(string value)
        {
            this.IsValid = this.Evaluate(value);
            return this.IsValid;
        }

        private bool Evaluate(string value)
        {
            switch (this.Kind)
            {
                case ScrudValidatorKind.Required:
                    return EvaluateRequired(value, this.InitialValue);
                case ScrudValidatorKind.Regex:
                    return EvaluateRegex(value, this.ValidationExpression);
                case ScrudValidatorKind.CompareDate:
                case ScrudValidatorKind.CompareCurrency:
                case ScrudValidatorKind.CompareInteger:
                    return this.EvaluateCompare(value);
                default:
                    return true;
            }
        }

        /// <summary>RequiredFieldValidator: the trimmed value must differ from the trimmed InitialValue.</summary>
        private static bool EvaluateRequired(string value, string initialValue)
        {
            if (value == null)
            {
                return true;
            }

            return !value.Trim().Equals((initialValue ?? string.Empty).Trim());
        }

        /// <summary>
        ///     RegularExpressionValidator: an empty (trimmed) value is valid; otherwise the expression
        ///     must match the whole value.
        /// </summary>
        private static bool EvaluateRegex(string value, string expression)
        {
            if (value == null || value.Trim().Length == 0)
            {
                return true;
            }

            if (string.IsNullOrEmpty(expression))
            {
                return true;
            }

            try
            {
                Match match = Regex.Match(value, expression);
                return match.Success && match.Index == 0 && match.Length == value.Length;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }

        /// <summary>
        ///     CompareValidator: an empty (trimmed) value is valid; the value must convert to the data type;
        ///     for the comparison operators it is compared with ValueToCompare.
        /// </summary>
        private bool EvaluateCompare(string value)
        {
            if (value == null || value.Trim().Length == 0)
            {
                return true;
            }

            switch (this.Kind)
            {
                case ScrudValidatorKind.CompareDate:
                {
                    DateTime date;
                    if (!TryConvertDate(value.Trim(), out date))
                    {
                        return false;
                    }

                    if (this.Operator == ScrudCompareOperator.DataTypeCheck)
                    {
                        return true;
                    }

                    DateTime compareTo;
                    if (!TryConvertDate(this.ValueToCompare, out compareTo))
                    {
                        return true;
                    }

                    return Compare(date.CompareTo(compareTo), this.Operator);
                }
                case ScrudValidatorKind.CompareInteger:
                {
                    int number;
                    if (!TryConvertInteger(value, out number))
                    {
                        return false;
                    }

                    if (this.Operator == ScrudCompareOperator.DataTypeCheck)
                    {
                        return true;
                    }

                    int compareTo;
                    if (!TryConvertInteger(this.ValueToCompare, out compareTo))
                    {
                        return true;
                    }

                    return Compare(number.CompareTo(compareTo), this.Operator);
                }
                case ScrudValidatorKind.CompareCurrency:
                {
                    decimal amount;
                    if (!TryConvertCurrency(value, out amount))
                    {
                        return false;
                    }

                    if (this.Operator == ScrudCompareOperator.DataTypeCheck)
                    {
                        return true;
                    }

                    decimal compareTo;
                    if (!TryConvertCurrency(this.ValueToCompare, out compareTo))
                    {
                        return true;
                    }

                    return Compare(amount.CompareTo(compareTo), this.Operator);
                }
                default:
                    return true;
            }
        }

        private static bool Compare(int comparison, ScrudCompareOperator op)
        {
            switch (op)
            {
                case ScrudCompareOperator.GreaterThan:
                    return comparison > 0;
                case ScrudCompareOperator.GreaterThanEqual:
                    return comparison >= 0;
                default:
                    return true;
            }
        }

        /// <summary>
        ///     BaseCompareValidator.Convert(Integer): an optional sign and digits (surrounding white space
        ///     allowed), within the Int32 range.
        /// </summary>
        private static bool TryConvertInteger(string text, out int result)
        {
            result = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            if (!Regex.IsMatch(text, @"^\s*[-\+]?\d+\s*$"))
            {
                return false;
            }

            return int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        /// <summary>
        ///     BaseCompareValidator.Convert(Currency) in the current culture: an optional sign, digits with
        ///     optional currency group separators, and at most CurrencyDecimalDigits decimals after the
        ///     currency decimal separator. No currency symbol.
        /// </summary>
        private static bool TryConvertCurrency(string text, out decimal result)
        {
            result = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            NumberFormatInfo info = CultureInfo.CurrentCulture.NumberFormat;
            string decimalChar = info.CurrencyDecimalSeparator;
            string groupChar = info.CurrencyGroupSeparator;

            // A non-breaking space group separator also accepts a normal space (as WebForms did).
            string groupExpression = groupChar.Length == 1 && groupChar[0] == '\u00A0'
                ? @"[\u00A0\s]"
                : Regex.Escape(groupChar);

            int digits = info.CurrencyDecimalDigits;

            string groupsExpression = groupExpression.Length == 0 ? string.Empty : @"((\d+)" + groupExpression + @")*";

            string expression = @"^\s*(?<sign>[-\+])?(?<groups>" + groupsExpression + @")(?<last>\d+)"
                                + (digits > 0 ? "(" + Regex.Escape(decimalChar) + @"(?<decimals>\d{1," + digits.ToString(CultureInfo.InvariantCulture) + "}))?" : string.Empty)
                                + @"\s*$";

            Match match = Regex.Match(text, expression);

            if (!match.Success)
            {
                return false;
            }

            string integerPart = Regex.Replace(match.Groups["groups"].Value, @"\D", string.Empty) + match.Groups["last"].Value;
            string number = match.Groups["sign"].Value + integerPart;

            if (match.Groups["decimals"].Success && match.Groups["decimals"].Value.Length > 0)
            {
                number += "." + match.Groups["decimals"].Value;
            }

            return decimal.TryParse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result);
        }

        /// <summary>
        ///     BaseCompareValidator.Convert(Date): a date only (no time part) in the current culture
        ///     (same rule as the WebControls.Common DateValidator precedent).
        /// </summary>
        private static bool TryConvertDate(string value, out DateTime date)
        {
            date = DateTime.MinValue;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            CultureInfo culture = CultureInfo.CurrentCulture;
            string[] patterns = culture.DateTimeFormat.GetAllDateTimePatterns('d');

            if (DateTime.TryParseExact(value, patterns, culture, DateTimeStyles.AllowWhiteSpaces, out date))
            {
                return true;
            }

            // Anything carrying a time part is not a date.
            if (value.IndexOf(':') >= 0)
            {
                date = DateTime.MinValue;
                return false;
            }

            return DateTime.TryParse(value, culture, DateTimeStyles.AllowWhiteSpaces, out date) && date.TimeOfDay == TimeSpan.Zero;
        }
    }

    /// <summary>
    ///     A form field. Replaces the TextBox / DropDownList / RadioButtonList / FileUpload WebForms
    ///     controls created by the Controls/* builders. The element id is static (ClientIDMode.Static).
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ScrudFieldControl : IScrudRowItem
    {
        private string value;

        public ScrudFieldControl(ScrudFieldKind kind)
        {
            this.Kind = kind;
            this.InputType = "text";
            this.Items = new ScrudListItemCollection
            {
                ForceSelection = kind == ScrudFieldKind.DropDownList
            };
            this.Validators = new List<ScrudValidator>();
        }

        public string Id { get; set; }
        public ScrudFieldKind Kind { get; private set; }
        public string CssClass { get; set; }

        /// <summary>maxlength attribute; rendered only when greater than zero.</summary>
        public int MaxLength { get; set; }

        /// <summary>TextBox.ReadOnly: rendered as readonly; posted values are ignored.</summary>
        public bool ReadOnly { get; set; }

        /// <summary>
        ///     The disabled attribute (DropDownList) / Enabled = false (RadioButtonList, rendered with
        ///     the aspNetDisabled class). Posted values are ignored, as the browser does not post them.
        /// </summary>
        public bool Disabled { get; set; }

        /// <summary>The input type of a TextBox: "text" or "password".</summary>
        public string InputType { get; set; }

        public string DataType { get; set; }
        public string ColumnName { get; set; }

        /// <summary>The list items of a DropDownList / RadioButtonList.</summary>
        public ScrudListItemCollection Items { get; private set; }

        /// <summary>The validators attached to this control, in the original AddRow order.</summary>
        public IList<ScrudValidator> Validators { get; private set; }

        /// <summary>The file selected in a FileUpload field (FileUpload.PostedFile).</summary>
        [CLSCompliant(false)]
        public IBrowserFile File { get; set; }

        /// <summary>The rendered element (input / select / radio table / file input).</summary>
        [CLSCompliant(false)]
        public ElementReference Element { get; set; }

        /// <summary>
        ///     The control value, like WebForms <c>Text</c> / the validation property:
        ///     TextBox → the text; DropDownList / RadioButtonList → SelectedValue;
        ///     FileUpload → the selected file name (FileUpload.FileName), or an empty string.
        /// </summary>
        public string Value
        {
            get
            {
                switch (this.Kind)
                {
                    case ScrudFieldKind.DropDownList:
                    case ScrudFieldKind.RadioButtonList:
                        return this.Items.SelectedValue;
                    case ScrudFieldKind.FileUpload:
                        return this.File == null ? string.Empty : this.File.Name;
                    default:
                        // TextBox.Text never returns null.
                        return this.value ?? string.Empty;
                }
            }
            set
            {
                switch (this.Kind)
                {
                    case ScrudFieldKind.DropDownList:
                    case ScrudFieldKind.RadioButtonList:
                        this.Items.SelectedValue = value;
                        break;
                    case ScrudFieldKind.FileUpload:
                        if (string.IsNullOrEmpty(value))
                        {
                            this.File = null;
                        }

                        break;
                    default:
                        this.value = value;
                        break;
                }
            }
        }

        /// <summary>True when every attached validator is valid.</summary>
        public bool IsValid
        {
            get { return this.Validators.All(v => v.IsValid); }
        }

        /// <summary>
        ///     Applies a value read from the browser at submit time with the WebForms LoadPostData rules:
        ///     a ReadOnly TextBox and a disabled list keep their value; a list selects the posted item when
        ///     it exists; a radio list with nothing checked keeps its selection; a FileUpload whose input
        ///     was cleared (e.g. by the form reset) drops its file.
        /// </summary>
        public void ApplyPostedValue(string postedValue)
        {
            switch (this.Kind)
            {
                case ScrudFieldKind.TextBox:
                    if (this.ReadOnly || postedValue == null)
                    {
                        return;
                    }

                    this.value = postedValue;
                    return;

                case ScrudFieldKind.DropDownList:
                case ScrudFieldKind.RadioButtonList:
                    if (this.Disabled || postedValue == null)
                    {
                        return;
                    }

                    if (this.Kind == ScrudFieldKind.RadioButtonList && postedValue.Length == 0)
                    {
                        return;
                    }

                    ScrudListItem item = this.Items.FindByValue(postedValue);

                    if (item != null)
                    {
                        this.Items.ClearSelection();
                        item.Selected = true;
                    }

                    return;

                case ScrudFieldKind.FileUpload:
                    if (string.IsNullOrEmpty(postedValue))
                    {
                        this.File = null;
                    }

                    return;
            }
        }

        /// <summary>Runs every attached validator against <see cref="Value" /> (client-side validation on change).</summary>
        public bool Validate()
        {
            string current = this.Value;
            bool valid = true;

            foreach (ScrudValidator validator in this.Validators)
            {
                if (!validator.Validate(current))
                {
                    valid = false;
                }
            }

            return valid;
        }
    }

    /// <summary>
    ///     A row of the <c>&lt;table role="scrud"&gt;</c> form table. Replaces the HtmlTableRow built by
    ///     ScrudFactoryHelper.AddRow / AddDropDownList.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class ScrudFormRow
    {
        public ScrudFormRow()
        {
            this.Controls = new List<ScrudFieldControl>();
            this.Items = new List<IScrudRowItem>();
        }

        /// <summary>The label cell markup: <c>&lt;label for='{id}'&gt;{label}&lt;/label&gt;</c>.</summary>
        public string LabelHtml { get; set; }

        /// <summary>The id the label points at (the first control of the row).</summary>
        public string LabelForId { get; set; }

        /// <summary>True for a foreign-key row (nested item-selector table).</summary>
        public bool IsDropDownRow { get; set; }

        /// <summary>The field controls of the row.</summary>
        public IList<ScrudFieldControl> Controls { get; private set; }

        /// <summary>Everything in the control cell (fields and validator spans) in render order.</summary>
        public IList<IScrudRowItem> Items { get; private set; }

        /// <summary>The item selector anchor of a dropdown row, or null.</summary>
        public ScrudItemSelectorAnchor ItemSelectorAnchor { get; set; }

        /// <summary>The style of the item selector cell (<c>width:24px;</c> when an anchor exists).</summary>
        public string ItemSelectorCellStyle { get; set; }

        /// <summary>Every field of the given rows, in form order.</summary>
        public static IEnumerable<ScrudFieldControl> GetFields(IEnumerable<ScrudFormRow> rows)
        {
            if (rows == null)
            {
                return Enumerable.Empty<ScrudFieldControl>();
            }

            return rows.Where(row => row != null).SelectMany(row => row.Controls).Where(control => control != null);
        }

        /// <summary>Finds a field by its static id (the FindControl replacement). Returns null when missing.</summary>
        public static ScrudFieldControl FindControl(IEnumerable<ScrudFormRow> rows, string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            return GetFields(rows).FirstOrDefault(control => string.Equals(control.Id, id, StringComparison.Ordinal));
        }

        /// <summary>
        ///     Page.Validate() / Page.IsValid replacement: runs every validator of every field and returns
        ///     true when all are valid. <paramref name="focusControl" /> receives the control of the first
        ///     failed validator with SetFocusOnError (null when the form is valid).
        /// </summary>
        public static bool ValidateRows(IEnumerable<ScrudFormRow> rows, out ScrudFieldControl focusControl)
        {
            focusControl = null;
            bool valid = true;

            foreach (ScrudFieldControl control in GetFields(rows))
            {
                string current = control.Value;

                foreach (ScrudValidator validator in control.Validators)
                {
                    if (!validator.Validate(current))
                    {
                        valid = false;

                        if (focusControl == null && validator.SetFocusOnError)
                        {
                            focusControl = control;
                        }
                    }
                }
            }

            return valid;
        }
    }
}
