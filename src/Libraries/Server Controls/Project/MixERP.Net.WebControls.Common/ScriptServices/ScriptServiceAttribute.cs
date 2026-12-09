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
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace MixERP.Net.WebControls.Common.ScriptServices
{
    /// <summary>
    ///     Applies the ASMX script service conventions to a controller: every action parameter is read from the
    ///     posted JSON object, results are wrapped in { "d": ... } and serialized like JavaScriptSerializer did
    ///     (PascalCase members, "\/Date(ticks)\/" dates), and exceptions become a 500 response with a JSON body
    ///     carrying Message and ExceptionType, which the client scripts display.
    /// </summary>
    [CLSCompliant(false)]
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public sealed class ScriptServiceAttribute : Attribute, IControllerModelConvention, IAsyncResultFilter, IExceptionFilter
    {
        internal static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
        {
            DateFormatHandling = DateFormatHandling.MicrosoftDateFormat,
            DateTimeZoneHandling = DateTimeZoneHandling.Local,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore
        };

        public void Apply(ControllerModel controller)
        {
            foreach (ActionModel action in controller.Actions)
            {
                foreach (ParameterModel parameter in action.Parameters)
                {
                    parameter.BindingInfo = new BindingInfo
                    {
                        BindingSource = BindingSource.Custom,
                        BinderType = typeof(ScriptServiceParameterBinder),
                        BinderModelName = parameter.ParameterName
                    };
                }
            }
        }

        public async System.Threading.Tasks.Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            object value = null;
            bool wrap = false;

            ObjectResult objectResult = context.Result as ObjectResult;

            if (objectResult != null)
            {
                value = objectResult.Value;
                wrap = true;
            }
            else if (context.Result is EmptyResult)
            {
                wrap = true;
            }

            if (wrap)
            {
                context.Result = new ContentResult
                {
                    Content = JsonConvert.SerializeObject(new { d = value }, SerializerSettings),
                    ContentType = "application/json; charset=utf-8",
                    StatusCode = 200
                };
            }

            await next();
        }

        public void OnException(ExceptionContext context)
        {
            Exception exception = context.Exception;

            while (exception is TargetInvocationException && exception.InnerException != null)
            {
                exception = exception.InnerException;
            }

            IHostEnvironment environment = context.HttpContext.RequestServices.GetService<IHostEnvironment>();
            bool details = environment != null && environment.IsDevelopment();

            var error = new
            {
                Message = exception.Message,
                StackTrace = details ? exception.StackTrace : string.Empty,
                ExceptionType = exception.GetType().FullName
            };

            context.Result = new ContentResult
            {
                Content = JsonConvert.SerializeObject(error, SerializerSettings),
                ContentType = "application/json; charset=utf-8",
                StatusCode = 500
            };

            context.HttpContext.Response.Headers["jsonerror"] = "true";
            context.ExceptionHandled = true;
        }
    }
}
