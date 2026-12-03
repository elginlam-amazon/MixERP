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
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MixERP.Net.Core.Modules.Inventory.Services.Entry
{
    /// <summary>
    ///     Replaces <c>new JavaScriptSerializer().Deserialize&lt;dynamic&gt;(json)</c> in the entry services. The posted
    ///     grid data is a JSON array (of row arrays from <c>tableToJSON</c>, or of row objects for the adjustment), and
    ///     each cell is handed to <c>Conversion.TryCast*</c> as the same CLR value JavaScriptSerializer produced
    ///     (string, integral number, decimal, bool or null).
    /// </summary>
    internal static class JsonRows
    {
        /// <summary>
        ///     Parses the posted JSON text. Strings are kept verbatim (no date parsing) and fractional numbers are read
        ///     as <see cref="decimal" />, as JavaScriptSerializer did.
        /// </summary>
        internal static JArray Parse(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            JToken parsed;

            using (StringReader textReader = new StringReader(json))
            using (JsonTextReader reader = new JsonTextReader(textReader))
            {
                reader.DateParseHandling = DateParseHandling.None;
                reader.FloatParseHandling = FloatParseHandling.Decimal;
                parsed = JToken.ReadFrom(reader);
            }

            JArray rows = parsed as JArray;

            if (rows == null)
            {
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "Invalid grid data: a JSON array was expected, but {0} was found.", parsed.Type));
            }

            return rows;
        }

        /// <summary>
        ///     The cell at <paramref name="index" /> of a row array (<c>item[index]</c>).
        /// </summary>
        internal static object Cell(JToken row, int index)
        {
            JArray array = row as JArray;

            if (array == null)
            {
                throw new InvalidOperationException("Invalid grid data: each row must be a JSON array.");
            }

            return Raw(array[index]);
        }

        /// <summary>
        ///     The member <paramref name="name" /> of a row object (<c>item["Name"]</c>).
        /// </summary>
        internal static object Member(JToken row, string name)
        {
            JObject obj = row as JObject;

            if (obj == null)
            {
                throw new InvalidOperationException("Invalid grid data: each row must be a JSON object.");
            }

            JToken value;

            if (!obj.TryGetValue(name, StringComparison.Ordinal, out value))
            {
                throw new KeyNotFoundException(string.Format(CultureInfo.InvariantCulture, "The given key '{0}' was not present in the dictionary.", name));
            }

            return Raw(value);
        }

        private static object Raw(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
            {
                return null;
            }

            JValue value = token as JValue;

            if (value != null)
            {
                return value.Value;
            }

            return token.ToString(Formatting.None);
        }
    }
}
