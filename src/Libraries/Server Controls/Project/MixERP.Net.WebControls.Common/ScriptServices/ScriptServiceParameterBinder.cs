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
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MixERP.Net.WebControls.Common.ScriptServices
{
    /// <summary>
    ///     Binds a script service parameter from the JSON object posted by the client (ASMX ScriptService style),
    ///     or from the query string for GET calls. Strings are converted to the parameter type with the invariant
    ///     culture, as the ASMX JSON handler did.
    /// </summary>
    [CLSCompliant(false)]
    public sealed class ScriptServiceParameterBinder : IModelBinder
    {
        private const string BodyKey = "MixERP.ScriptService.Body";

        public async Task BindModelAsync(ModelBindingContext bindingContext)
        {
            if (bindingContext == null)
            {
                throw new ArgumentNullException(nameof(bindingContext));
            }

            HttpContext httpContext = bindingContext.HttpContext;
            JObject body = await ReadBodyAsync(httpContext);
            string name = bindingContext.ModelName;
            Type type = bindingContext.ModelType;

            JToken token = body?.GetValue(name, StringComparison.OrdinalIgnoreCase);

            if (token == null && httpContext.Request.Query.ContainsKey(name))
            {
                token = new JValue(httpContext.Request.Query[name].ToString());
            }

            if (token == null)
            {
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "Invalid web service call, missing value for parameter: '{0}'.", name));
            }

            bindingContext.Result = ModelBindingResult.Success(Convert(token, type));
        }

        private static object Convert(JToken token, Type type)
        {
            if (token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
            {
                return type.IsValueType && Nullable.GetUnderlyingType(type) == null ? Activator.CreateInstance(type) : null;
            }

            if (type == typeof(string))
            {
                return token.Type == JTokenType.String ? token.Value<string>() : token.ToString(Formatting.None);
            }

            if (token.Type == JTokenType.String)
            {
                string value = token.Value<string>();
                TypeConverter converter = TypeDescriptor.GetConverter(Nullable.GetUnderlyingType(type) ?? type);

                if (string.IsNullOrEmpty(value) && Nullable.GetUnderlyingType(type) != null)
                {
                    return null;
                }

                if (converter.CanConvertFrom(typeof(string)) && !(value.StartsWith("/Date(", StringComparison.Ordinal)))
                {
                    return converter.ConvertFromInvariantString(value);
                }
            }

            return token.ToObject(type, JsonSerializer.Create(ScriptServiceAttribute.SerializerSettings));
        }

        private static async Task<JObject> ReadBodyAsync(HttpContext httpContext)
        {
            if (httpContext.Items.TryGetValue(BodyKey, out object cached))
            {
                return cached as JObject;
            }

            JObject body = null;

            if (HttpMethods.IsPost(httpContext.Request.Method))
            {
                using (StreamReader reader = new StreamReader(httpContext.Request.Body))
                {
                    string json = await reader.ReadToEndAsync();

                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        using (JsonTextReader jsonReader = new JsonTextReader(new StringReader(json)))
                        {
                            jsonReader.DateParseHandling = DateParseHandling.None;
                            jsonReader.FloatParseHandling = FloatParseHandling.Decimal;
                            body = JToken.Load(jsonReader) as JObject;
                        }
                    }
                }
            }

            httpContext.Items[BodyKey] = body;
            return body;
        }
    }
}
