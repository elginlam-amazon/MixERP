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
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Primitives;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Serilog;

namespace MixERP.Net.FrontEnd.Base.Services
{
    /// <summary>
    ///     ASMX-compatible minimal API endpoints (ASP.NET AJAX script-service wire format), so the existing jQuery
    ///     callers keep working unchanged.
    ///     <list type="bullet">
    ///         <item>
    ///             Input: a JSON object body (<c>{"catalog":"x"}</c>, as built by <c>appendParameter</c>/<c>getData</c>),
    ///             or form fields / query-string values (the Web.config HttpGet/HttpPost protocols). Parameter names
    ///             are matched case-insensitively; JSON <c>true</c>/<c>"true"</c> bind to bool, numbers and numeric
    ///             strings to int/long/decimal, objects/arrays to complex types.
    ///         </item>
    ///         <item>Success: <c>200 {"d": value}</c>.</item>
    ///         <item>
    ///             Exception: <c>500 {"Message": ex.Message, "StackTrace": "", "ExceptionType": "&lt;full type name&gt;"}</c>
    ///             with the <c>jsonerror: true</c> header; the clients read <c>$.parseJSON(xhr.responseText).Message</c>.
    ///         </item>
    ///         <item>
    ///             Serialization: Newtonsoft.Json, Microsoft date format (<c>"\/Date(ms)\/"</c>, milliseconds since the UTC
    ///             epoch; Local/Unspecified DateTimes converted with ToUniversalTime as JavaScriptSerializer did —
    ///             <see cref="MicrosoftDateTimeConverter" />), PascalCase
    ///             property names, HTML-sensitive characters escaped, maximum JSON length 5,000,000 characters
    ///             (Web.config <c>maxJsonLength</c>).
    ///         </item>
    ///     </list>
    ///     Handler parameters of type <see cref="HttpContext" />, <see cref="HttpRequest" />, <see cref="HttpResponse" />,
    ///     <see cref="ISession" /> (loaded before the call), <see cref="ClaimsPrincipal" /> and <see cref="CancellationToken" />
    ///     are supplied from the request; other non-simple parameters that are not in the input are resolved from
    ///     <c>RequestServices</c>; parameters with a default value are optional.
    /// </summary>
    /// <example>
    ///     <code>
    ///     app.MapAsmx("/Services/Office.asmx/GetOffices", (string catalog) =&gt; Offices.GetOffices(catalog)).AllowAnonymous();
    ///     </code>
    /// </example>
    [CLSCompliant(false)]
    public static class AsmxEndpoint
    {
        /// <summary>
        ///     Web.config <c>&lt;jsonSerialization maxJsonLength="5000000"/&gt;</c>.
        /// </summary>
        public const int MaxJsonLength = 5000000;

        private const string JsonContentType = "application/json; charset=utf-8";

        private static readonly JsonSerializerSettings Settings = CreateSettings();
        private static readonly JsonSerializer Serializer = JsonSerializer.Create(Settings);

        /// <summary>
        ///     The serializer settings of the ASMX wire format (Microsoft date format via <see cref="MicrosoftDateTimeConverter" />,
        ///     PascalCase, HTML escaping).
        /// </summary>
        public static JsonSerializerSettings SerializerSettings
        {
            get { return Settings; }
        }

        /// <summary>
        ///     Maps <paramref name="pattern" /> (e.g. <c>/Services/User.asmx/Authenticate</c>) for GET and POST to the
        ///     handler with the ASMX wire format, and disables antiforgery validation (the jQuery clients send no token).
        ///     Chain <c>.RequireAuthorization()</c> / <c>.AllowAnonymous()</c> on the result.
        /// </summary>
        public static IEndpointConventionBuilder MapAsmx(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            if (string.IsNullOrWhiteSpace(pattern))
            {
                throw new ArgumentNullException(nameof(pattern));
            }

            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            ParameterInfo[] parameters = handler.Method.GetParameters();

            return endpoints.MapMethods(pattern, new[] { HttpMethods.Get, HttpMethods.Post },
                context => InvokeAsync(context, handler, parameters))
                .DisableAntiforgery();
        }

        /// <summary>
        ///     Writes <c>200 {"d": value}</c>.
        /// </summary>
        public static async Task WriteResultAsync(HttpContext context, object value)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var envelope = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                { "d", value }
            };

            string json = JsonConvert.SerializeObject(envelope, Settings);

            if (json.Length > MaxJsonLength)
            {
                throw new InvalidOperationException("Error during serialization or deserialization using the JSON JavaScriptSerializer. The length of the string exceeds the value set on the maxJsonLength property.");
            }

            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = JsonContentType;
            context.Response.Headers.CacheControl = "private, max-age=0";
            await context.Response.WriteAsync(json, Encoding.UTF8).ConfigureAwait(false);
        }

        /// <summary>
        ///     Writes <c>500 {"Message","StackTrace","ExceptionType"}</c> (the ASMX script-service error shape).
        /// </summary>
        public static async Task WriteErrorAsync(HttpContext context, Exception exception)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (exception == null)
            {
                throw new ArgumentNullException(nameof(exception));
            }

            var error = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                { "Message", exception.Message },
                { "StackTrace", string.Empty },
                { "ExceptionType", exception.GetType().FullName }
            };

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = JsonContentType;
            context.Response.Headers["jsonerror"] = "true";
            await context.Response.WriteAsync(JsonConvert.SerializeObject(error, Settings), Encoding.UTF8).ConfigureAwait(false);
        }

        /// <summary>
        ///     Reads the call parameters: query string first, then the form fields or the JSON object body (which win).
        /// </summary>
        public static async Task<IDictionary<string, JToken>> ReadParametersAsync(HttpContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var input = new Dictionary<string, JToken>(StringComparer.OrdinalIgnoreCase);
            HttpRequest request = context.Request;

            foreach (KeyValuePair<string, StringValues> pair in request.Query)
            {
                input[pair.Key] = ToToken(pair.Value);
            }

            if (!HttpMethods.IsPost(request.Method))
            {
                return input;
            }

            if (request.HasFormContentType)
            {
                IFormCollection form = await request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);

                foreach (KeyValuePair<string, StringValues> pair in form)
                {
                    input[pair.Key] = ToToken(pair.Value);
                }

                return input;
            }

            string body;

            using (var reader = new StreamReader(request.Body, Encoding.UTF8, true, 4096, true))
            {
                body = await reader.ReadToEndAsync(context.RequestAborted).ConfigureAwait(false);
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                return input;
            }

            if (body.Length > MaxJsonLength)
            {
                throw new InvalidOperationException("Error during serialization or deserialization using the JSON JavaScriptSerializer. The length of the string exceeds the value set on the maxJsonLength property.");
            }

            JToken parsed;

            try
            {
                using (var textReader = new StringReader(body))
                using (var jsonReader = new JsonTextReader(textReader))
                {
                    //Keep strings as sent: a string parameter must receive the raw text, not a re-formatted date.
                    jsonReader.DateParseHandling = DateParseHandling.None;
                    jsonReader.FloatParseHandling = FloatParseHandling.Decimal;
                    parsed = JToken.ReadFrom(jsonReader);
                }
            }
            catch (JsonReaderException ex)
            {
                throw new ArgumentException("Invalid JSON primitive: " + ex.Message, ex);
            }

            JObject obj = parsed as JObject;

            if (obj == null)
            {
                if (parsed.Type == JTokenType.Null)
                {
                    return input;
                }

                throw new InvalidOperationException("Invalid web service call: the request body must be a JSON object.");
            }

            foreach (JProperty property in obj.Properties())
            {
                input[property.Name] = property.Value;
            }

            return input;
        }

        private static async Task InvokeAsync(HttpContext context, Delegate handler, ParameterInfo[] parameters)
        {
            try
            {
                IDictionary<string, JToken> input = await ReadParametersAsync(context).ConfigureAwait(false);
                object[] arguments = new object[parameters.Length];

                for (int i = 0; i < parameters.Length; i++)
                {
                    arguments[i] = await BindParameterAsync(context, parameters[i], input).ConfigureAwait(false);
                }

                object result;

                try
                {
                    result = handler.DynamicInvoke(arguments);
                }
                catch (TargetInvocationException ex) when (ex.InnerException != null)
                {
                    ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                    throw;
                }

                result = await UnwrapAsync(result, handler.Method.ReturnType).ConfigureAwait(false);
                await WriteResultAsync(context, result).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (context.Response.HasStarted)
                {
                    Log.Error(ex, "ASMX endpoint {Path} failed after the response had started.", context.Request.Path.Value);
                    throw;
                }

                Log.Debug(ex, "ASMX endpoint {Path} returned an error.", context.Request.Path.Value);
                context.Response.Clear();
                await WriteErrorAsync(context, ex).ConfigureAwait(false);
            }
        }

        private static async Task<object> BindParameterAsync(HttpContext context, ParameterInfo parameter, IDictionary<string, JToken> input)
        {
            Type type = parameter.ParameterType;

            if (type == typeof(HttpContext))
            {
                return context;
            }

            if (type == typeof(HttpRequest))
            {
                return context.Request;
            }

            if (type == typeof(HttpResponse))
            {
                return context.Response;
            }

            if (type == typeof(CancellationToken))
            {
                return context.RequestAborted;
            }

            if (type == typeof(ClaimsPrincipal))
            {
                return context.User;
            }

            if (type == typeof(ISession))
            {
                ISessionFeature feature = context.Features.Get<ISessionFeature>();

                if (feature == null || feature.Session == null)
                {
                    throw new InvalidOperationException("Session has not been configured for this application or request.");
                }

                await feature.Session.LoadAsync(context.RequestAborted).ConfigureAwait(false);
                return feature.Session;
            }

            JToken token;

            if (parameter.Name != null && input.TryGetValue(parameter.Name, out token))
            {
                return ConvertToken(token, type, parameter.Name);
            }

            if (!IsSimpleType(type) && context.RequestServices != null)
            {
                object service = context.RequestServices.GetService(type);

                if (service != null)
                {
                    return service;
                }
            }

            if (parameter.HasDefaultValue)
            {
                return parameter.DefaultValue;
            }

            throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "Invalid web service call, missing value for parameter: '{0}'.", parameter.Name));
        }

        private static object ConvertToken(JToken token, Type type, string name)
        {
            Type underlying = Nullable.GetUnderlyingType(type);

            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
            {
                if (!type.IsValueType || underlying != null)
                {
                    return null;
                }

                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "Cannot convert null to a value type (parameter '{0}').", name));
            }

            if (type == typeof(string))
            {
                JValue value = token as JValue;

                if (value != null)
                {
                    return Convert.ToString(value.Value, CultureInfo.InvariantCulture);
                }

                return token.ToString(Formatting.None);
            }

            if (type == typeof(object))
            {
                JValue value = token as JValue;
                return value != null ? value.Value : token;
            }

            Type target = underlying ?? type;

            if (underlying != null && token.Type == JTokenType.String && string.IsNullOrWhiteSpace((string)token))
            {
                return null;
            }

            try
            {
                if (target == typeof(bool) && token.Type == JTokenType.String)
                {
                    return bool.Parse(((string)token).Trim());
                }

                if (target.IsPrimitive || target == typeof(decimal))
                {
                    JValue value = token as JValue;

                    if (value != null && value.Value is IConvertible)
                    {
                        return Convert.ChangeType(value.Value, target, CultureInfo.InvariantCulture);
                    }
                }

                return token.ToObject(type, Serializer);
            }
            catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is OverflowException || ex is JsonException || ex is ArgumentException)
            {
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "Cannot convert the value of parameter '{0}' to {1}.", name, type.FullName), ex);
            }
        }

        private static async Task<object> UnwrapAsync(object result, Type returnType)
        {
            Task task = result as Task;

            if (task == null)
            {
                return returnType == typeof(void) ? null : result;
            }

            await task.ConfigureAwait(false);

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                PropertyInfo resultProperty = task.GetType().GetProperty("Result");
                return resultProperty == null ? null : resultProperty.GetValue(task);
            }

            return null;
        }

        private static bool IsSimpleType(Type type)
        {
            Type target = Nullable.GetUnderlyingType(type) ?? type;

            return target.IsPrimitive || target.IsEnum || target == typeof(string) || target == typeof(decimal) ||
                   target == typeof(DateTime) || target == typeof(DateTimeOffset) || target == typeof(Guid) ||
                   target == typeof(TimeSpan) || target == typeof(object);
        }

        private static JToken ToToken(StringValues values)
        {
            if (values.Count <= 1)
            {
                return new JValue((string)values);
            }

            var array = new JArray();

            foreach (string value in values)
            {
                array.Add(new JValue(value));
            }

            return array;
        }

        private static JsonSerializerSettings CreateSettings()
        {
            return new JsonSerializerSettings
            {
                ContractResolver = new DefaultContractResolver(),
                //DateTime / DateTime?: JavaScriptSerializer semantics (ToUniversalTime of Local/Unspecified values,
                //"\/Date(ms)\/" on the wire) through the converter; DateFormatHandling still covers DateTimeOffset.
                Converters = { new MicrosoftDateTimeConverter() },
                DateFormatHandling = DateFormatHandling.MicrosoftDateFormat,
                DateParseHandling = DateParseHandling.DateTime,
                StringEscapeHandling = StringEscapeHandling.EscapeHtml,
                NullValueHandling = NullValueHandling.Include,
                Formatting = Formatting.None
            };
        }
    }
}
