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
using Microsoft.AspNetCore.Http;
using MixERP.Net.Framework;
using Serilog;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     Global.asax <c>Application_Error</c> → <c>ApplicationError.Handle(Server.GetLastError())</c>, invoked by the
    ///     host's exception-handling middleware (Program.cs) for every unhandled request exception.
    ///     The algorithm is unchanged except for the <c>ThreadAbortException</c> branch, which was removed:
    ///     <c>Response.Redirect</c>/<c>Server.Transfer</c> no longer abort threads on .NET (thread abort does not exist).
    /// </summary>
    internal static class ApplicationError
    {
        /// <summary>
        ///     Handles the exception. Returns true when a MixERPException was handled (stored in session and the
        ///     response redirected to the runtime error page). Returns false when the caller must rethrow the original
        ///     exception (the legacy <c>throw ex;</c>), so the developer exception page / exception handler deals with it.
        /// </summary>
        internal static bool Handle(Exception ex, HttpContext context)
        {
            if (ex == null)
            {
                return true;
            }

            MixERPException exception = ex as MixERPException;

            if (exception != null)
            {
                Log.Verbose("Handling exception.");

                return HandleMixERPException(exception, context);
            }

            Log.Error("Exception occurred. {Exception}.", ex);

            var innerException = ex.InnerException as MixERPException;

            if (innerException != null)
            {
                return HandleMixERPException(innerException, context);
            }

            if (ex.InnerException != null)
            {
                Log.Error("Inner Exception. {InnerException}.", ex.InnerException);
            }

            return false;
        }

        private static bool HandleMixERPException(MixERPException exception, HttpContext context)
        {
            if (context == null || context.Response.HasStarted)
            {
                // Same as MixERPException.Handle without a usable response: nothing can be transferred.
                MixERPException.Handle(exception, context);
                return false;
            }

            MixERPException.Handle(exception, context);

            // MixERPException.Handle stores the exception in session and redirects to RuntimeErrorPath. When it could
            // not (no session), the error stays unhandled, as Application_Error left it in WebForms.
            return context.Response.StatusCode == StatusCodes.Status302Found;
        }
    }
}
