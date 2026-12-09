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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Serilog;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     Exception handler endpoint. Replaces Global.Application_Error, which passed the last error to
    ///     <see cref="ApplicationError.Handle" />.
    /// </summary>
    internal static class ApplicationErrorMiddleware
    {
        internal static Task HandleAsync(HttpContext context)
        {
            Exception exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

            try
            {
                ApplicationError.Handle(exception);
            }
            catch (Exception unhandled)
            {
                Log.Error("Unhandled exception. {Exception}.", unhandled);
            }

            if (!context.Response.HasStarted && context.Response.StatusCode < StatusCodes.Status300MultipleChoices)
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            }

            return Task.CompletedTask;
        }
    }
}
