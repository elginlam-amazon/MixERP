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

namespace MixERP.Net.Common.Models
{
    public enum UnitType
    {
        Pixel = 1,
        Point = 2,
        Pica = 3,
        Inch = 4,
        Mm = 5,
        Cm = 6,
        Percentage = 7,
        Em = 8,
        Ex = 9
    }

    /// <summary>
    ///     A CSS length (value + unit), e.g. "100px" or "50%". Replaces the WebForms <c>WebControls.Unit</c> structure
    ///     used for grid and panel widths; <see cref="ToString" /> renders the CSS value.
    /// </summary>
    public struct Unit : IEquatable<Unit>
    {
        public static readonly Unit Empty = new Unit();

        private readonly UnitType type;
        private readonly double value;

        public Unit(double value, UnitType type)
        {
            if (type == UnitType.Pixel)
            {
                // Pixel units are whole numbers, as in WebControls.Unit.
                value = (int)value;
            }

            this.value = value;
            this.type = type;
        }

        public bool IsEmpty
        {
            get { return this.type == 0; }
        }

        public UnitType Type
        {
            get { return this.IsEmpty ? UnitType.Pixel : this.type; }
        }

        public double Value
        {
            get { return this.value; }
        }

        public static Unit Pixel(int n)
        {
            return new Unit(n, UnitType.Pixel);
        }

        public static Unit Percentage(double n)
        {
            return new Unit(n, UnitType.Percentage);
        }

        public static Unit Point(int n)
        {
            return new Unit(n, UnitType.Point);
        }

        public static Unit Parse(string s)
        {
            return Parse(s, CultureInfo.CurrentCulture);
        }

        /// <summary>
        ///     Parses "100", "100px", "50%", "1.5em", "12pt", ... A number without a suffix is a pixel value.
        ///     An empty string yields <see cref="Empty" />; an invalid value throws <see cref="FormatException" />.
        /// </summary>
        public static Unit Parse(string s, CultureInfo culture)
        {
            if (culture == null)
            {
                culture = CultureInfo.CurrentCulture;
            }

            string trimmed = (s ?? string.Empty).Trim().ToLowerInvariant();

            if (trimmed.Length == 0)
            {
                return Empty;
            }

            int end = trimmed.Length;

            while (end > 0 && (char.IsLetter(trimmed[end - 1]) || trimmed[end - 1] == '%'))
            {
                end--;
            }

            string number = trimmed.Substring(0, end).Trim();
            string suffix = trimmed.Substring(end);

            UnitType unitType = GetUnitType(suffix, s);

            double parsed;

            if (number.Length == 0 || !double.TryParse(number, NumberStyles.Float, culture, out parsed))
            {
                throw new FormatException(string.Format(CultureInfo.InvariantCulture, "'{0}' cannot be parsed as a unit.", s));
            }

            return new Unit(parsed, unitType);
        }

        private static UnitType GetUnitType(string suffix, string original)
        {
            switch (suffix)
            {
                case "":
                case "px":
                    return UnitType.Pixel;
                case "%":
                    return UnitType.Percentage;
                case "em":
                    return UnitType.Em;
                case "ex":
                    return UnitType.Ex;
                case "pt":
                    return UnitType.Point;
                case "pc":
                    return UnitType.Pica;
                case "in":
                    return UnitType.Inch;
                case "mm":
                    return UnitType.Mm;
                case "cm":
                    return UnitType.Cm;
                default:
                    throw new FormatException(string.Format(CultureInfo.InvariantCulture, "'{0}' cannot be parsed as a unit.", original));
            }
        }

        private static string GetSuffix(UnitType unitType)
        {
            switch (unitType)
            {
                case UnitType.Percentage:
                    return "%";
                case UnitType.Em:
                    return "em";
                case UnitType.Ex:
                    return "ex";
                case UnitType.Point:
                    return "pt";
                case UnitType.Pica:
                    return "pc";
                case UnitType.Inch:
                    return "in";
                case UnitType.Mm:
                    return "mm";
                case UnitType.Cm:
                    return "cm";
                default:
                    return "px";
            }
        }

        public override string ToString()
        {
            return this.ToString(CultureInfo.InvariantCulture);
        }

        public string ToString(IFormatProvider provider)
        {
            if (this.IsEmpty)
            {
                return string.Empty;
            }

            return this.value.ToString(provider) + GetSuffix(this.type);
        }

        public bool Equals(Unit other)
        {
            return this.type == other.type && this.value.Equals(other.value);
        }

        public override bool Equals(object obj)
        {
            return obj is Unit && this.Equals((Unit)obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(this.type, this.value);
        }

        public static bool operator ==(Unit left, Unit right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(Unit left, Unit right)
        {
            return !left.Equals(right);
        }
    }
}
