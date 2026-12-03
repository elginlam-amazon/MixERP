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
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace MixERP.Net.FrontEnd.Base.Services
{
    /// <summary>
    ///     The <c>System.Web.Script.Serialization.JavaScriptSerializer</c> DateTime wire format of the ASMX script services,
    ///     for <see cref="DateTime" /> and <see cref="Nullable{DateTime}" />.
    ///     <list type="bullet">
    ///         <item>
    ///             Write: <c>"\/Date(&lt;milliseconds since 1970-01-01T00:00:00Z&gt;)\/"</c>. As JavaScriptSerializer did, the
    ///             value is converted with <see cref="DateTime.ToUniversalTime" />: <see cref="DateTimeKind.Local" /> and
    ///             <see cref="DateTimeKind.Unspecified" /> values (the Npgsql legacy timestamp behaviour returns
    ///             Unspecified) are treated as server-local time, <see cref="DateTimeKind.Utc" /> values are kept. (The
    ///             former <c>DateTimeZoneHandling.Utc</c> setting stamped Unspecified values as UTC without conversion,
    ///             shifting every date by the server's UTC offset.)
    ///         </item>
    ///         <item>
    ///             Read: the Microsoft format <c>"\/Date(ms)\/"</c> (an optional <c>+hhmm</c>/<c>-hhmm</c> suffix is accepted
    ///             and ignored, the milliseconds are UTC) → a <see cref="DateTimeKind.Utc" /> value, as
    ///             JavaScriptSerializer produced; any other string is parsed with the invariant culture (the
    ///             JavaScriptSerializer string → DateTime conversion); an already parsed JSON date token is returned as is.
    ///         </item>
    ///     </list>
    /// </summary>
    [CLSCompliant(false)]
    public sealed class MicrosoftDateTimeConverter : JsonConverter
    {
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly Regex MicrosoftDatePattern =
            new Regex(@"^\\?/Date\((?<ms>-?\d+)(?<offset>[+-]\d{4})?\)\\?/$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(DateTime) || objectType == typeof(DateTime?);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            DateTime dateTime = (DateTime)value;
            writer.WriteRawValue("\"\\/Date(" + ToJavaScriptMilliseconds(dateTime).ToString(CultureInfo.InvariantCulture) + ")\\/\"");
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            bool nullable = objectType == typeof(DateTime?);

            switch (reader.TokenType)
            {
                case JsonToken.Null:
                case JsonToken.Undefined:
                    if (nullable)
                    {
                        return null;
                    }

                    throw new JsonSerializationException("Cannot convert null to System.DateTime.");

                case JsonToken.Date:
                    if (reader.Value is DateTimeOffset)
                    {
                        return ((DateTimeOffset)reader.Value).UtcDateTime;
                    }

                    return (DateTime)reader.Value;

                case JsonToken.String:
                    string text = ((string)reader.Value ?? string.Empty).Trim();

                    if (text.Length == 0 && nullable)
                    {
                        return null;
                    }

                    DateTime parsed;

                    if (TryParseMicrosoftDate(text, out parsed))
                    {
                        return parsed;
                    }

                    return DateTime.Parse(text, CultureInfo.InvariantCulture);

                default:
                    throw new JsonSerializationException(string.Format(CultureInfo.InvariantCulture,
                        "Unexpected token {0} when parsing a date.", reader.TokenType));
            }
        }

        /// <summary>
        ///     JavaScriptSerializer: <c>(value.ToUniversalTime().Ticks - DatetimeMinTimeTicks) / 10000</c>.
        /// </summary>
        public static long ToJavaScriptMilliseconds(DateTime value)
        {
            DateTime utc = value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
            return (utc.Ticks - Epoch.Ticks) / TimeSpan.TicksPerMillisecond;
        }

        /// <summary>
        ///     Parses <c>/Date(ms)/</c> or <c>\/Date(ms)\/</c> (optional time-zone suffix) to a UTC DateTime.
        /// </summary>
        public static bool TryParseMicrosoftDate(string text, out DateTime value)
        {
            value = default(DateTime);

            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            Match match = MicrosoftDatePattern.Match(text);

            if (!match.Success)
            {
                return false;
            }

            long milliseconds;

            if (!long.TryParse(match.Groups["ms"].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out milliseconds))
            {
                return false;
            }

            value = Epoch.AddTicks(milliseconds * TimeSpan.TicksPerMillisecond);
            return true;
        }
    }
}
