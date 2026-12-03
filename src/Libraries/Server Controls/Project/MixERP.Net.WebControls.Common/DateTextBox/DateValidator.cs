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

using System;
using System.Globalization;

namespace MixERP.Net.WebControls.Common
{
    /// <summary>
    ///     Comparison operator of a <see cref="DateValidator" /> (the subset of the WebForms
    ///     ValidationCompareOperator used by <see cref="DateTextBox" />).
    /// </summary>
    public enum DateValidatorOperator
    {
        /// <summary>Only checks that the text is non-empty (RequiredFieldValidator behaviour).</summary>
        Required,

        /// <summary>The date must be greater than <see cref="DateValidator.ValueToCompare" />.</summary>
        GreaterThan,

        /// <summary>The date must be less than <see cref="DateValidator.ValueToCompare" />.</summary>
        LessThan
    }

    /// <summary>
    ///     Server-side validation rule rendered by <see cref="DateTextBox" /> as a static validator span.
    ///     Replaces the WebForms RequiredFieldValidator / CompareValidator (Type=Date) child controls.
    /// </summary>
    public sealed class DateValidator
    {
        public DateValidator()
        {
            this.IsValid = true;
        }

        /// <summary>The DOM id of the rendered validator span.</summary>
        public string Id { get; set; }

        /// <summary>Id of the input being validated.</summary>
        public string ControlToValidate { get; set; }

        public string CssClass { get; set; }

        public string ErrorMessage { get; set; }

        public DateValidatorOperator Operator { get; set; }

        /// <summary>The (current culture) date string the input is compared to.</summary>
        public string ValueToCompare { get; set; }

        public bool SetFocusOnError { get; set; }

        public bool IsValid { get; set; }

        /// <summary>
        ///     Evaluates the rule against the supplied text and stores the outcome in <see cref="IsValid" />.
        /// </summary>
        public bool Validate(string text)
        {
            this.IsValid = this.Evaluate(text);
            return this.IsValid;
        }

        private bool Evaluate(string text)
        {
            string value = text == null ? string.Empty : text.Trim();

            if (this.Operator == DateValidatorOperator.Required)
            {
                return value.Length > 0;
            }

            // Like CompareValidator: an empty value is valid (RequiredFieldValidator covers emptiness).
            if (value.Length == 0)
            {
                return true;
            }

            DateTime date;
            if (!TryParseUserDate(value, out date))
            {
                return false;
            }

            DateTime compareTo;
            if (!TryParseDate(this.ValueToCompare, out compareTo))
            {
                // Nothing valid to compare to: only the data-type check applies.
                return true;
            }

            switch (this.Operator)
            {
                case DateValidatorOperator.GreaterThan:
                    return date > compareTo;
                case DateValidatorOperator.LessThan:
                    return date < compareTo;
                default:
                    return true;
            }
        }

        /// <summary>
        ///     Parses user input like CompareValidator Type=Date: a date only (no time part), in the current culture.
        /// </summary>
        private static bool TryParseUserDate(string value, out DateTime date)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            string[] patterns = culture.DateTimeFormat.GetAllDateTimePatterns('d');

            if (DateTime.TryParseExact(value, patterns, culture, DateTimeStyles.AllowWhiteSpaces, out date))
            {
                return true;
            }

            // CompareValidator also accepted other separators and two-digit years in the culture's day/month order;
            // anything carrying a time part is not a date.
            if (value.IndexOf(':') >= 0)
            {
                date = DateTime.MinValue;
                return false;
            }

            return DateTime.TryParse(value, culture, DateTimeStyles.AllowWhiteSpaces, out date) && date.TimeOfDay == TimeSpan.Zero;
        }

        /// <summary>Parses the internal compare value (produced by DateTime.ToString() or the "1/1/1900" literal).</summary>
        private static bool TryParseDate(string value, out DateTime date)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                date = DateTime.MinValue;
                return false;
            }

            return DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.None, out date) ||
                   DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }
    }
}
