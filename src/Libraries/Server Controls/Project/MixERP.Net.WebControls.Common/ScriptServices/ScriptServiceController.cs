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
using Microsoft.AspNetCore.Mvc;

namespace MixERP.Net.WebControls.Common.ScriptServices
{
    /// <summary>
    ///     Base class for the former ASMX script services (System.Web.Services.WebService with [ScriptService]).
    ///     Each service keeps its old URL (for example /Modules/Sales/Services/Entry/DirectSales.asmx/Save) and its
    ///     JSON contract: arguments are posted as one JSON object with a member per parameter, and results are
    ///     returned as { "d": result }, so the existing client scripts keep working unchanged.
    /// </summary>
    [CLSCompliant(false)]
    [ScriptService]
    public abstract class ScriptServiceController : ControllerBase
    {
        /// <summary>The System.Web compatible context of the current request (WebService.Context).</summary>
        protected System.Web.HttpContext Context
        {
            get { return System.Web.HttpContext.Current; }
        }

        /// <summary>The session of the current request (WebService.Session).</summary>
        protected System.Web.SessionState.HttpSessionState Session
        {
            get { return this.Context?.Session; }
        }

        /// <summary>Server utilities of the current request (WebService.Server).</summary>
        protected System.Web.HttpServerUtility Server
        {
            get { return this.Context?.Server; }
        }
    }
}
