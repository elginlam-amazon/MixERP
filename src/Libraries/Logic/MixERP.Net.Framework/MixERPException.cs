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
using System.Runtime.Serialization;
using System.Text.Json;
using MixERP.Net.Framework.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Serilog;

namespace MixERP.Net.Framework
{
    [Serializable]
    public class MixERPException : Exception
    {
        /// <summary>
        ///     The session/request item key under which the handled exception is stored.
        /// </summary>
        public const string SessionKey = "ex";

        private static string runtimeErrorPath = "~/Site/RuntimeError";
        private readonly string dbConstraintName;

        public MixERPException()
        {
        }

        public MixERPException(string message)
            : base(message)
        {
        }

        public MixERPException(string message, Exception exception)
            : base(message, exception)
        {
        }

        public MixERPException(string message, Exception exception, string dbConstraintName)
            : base(message, exception)
        {
            this.dbConstraintName = dbConstraintName;
        }

        [Obsolete("Formatter-based serialization is obsolete (SYSLIB0051).")]
        public MixERPException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }

        public string DBConstraintName
        {
            get { return this.dbConstraintName; }
        }

        /// <summary>
        ///     The application-relative path of the runtime error page the user is sent to by
        ///     <see cref="Handle(MixERPException)" />. The host can map this to its converted route.
        /// </summary>
        public static string RuntimeErrorPath
        {
            get { return runtimeErrorPath; }
            set
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    runtimeErrorPath = value;
                }
            }
        }

        [Obsolete("Formatter-based serialization is obsolete (SYSLIB0051).")]
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
        }

        public static void Handle(MixERPException ex)
        {
            Handle(ex, HttpContextProvider.Current);
        }

        [CLSCompliant(false)]
        public static void Handle(MixERPException ex, HttpContext context)
        {
            if (ex == null)
            {
                return;
            }

            if (context == null)
            {
                Log.Warning(ex, "MixERPException could not be handled because there is no current HTTP context.");
                return;
            }

            ISession session = context.Features.Get<ISessionFeature>()?.Session;

            if (session != null)
            {
                if (context.Response.HasStarted)
                {
                    Log.Warning(ex, "Could not transfer the request to {RuntimeErrorPath} because the response has already started.", RuntimeErrorPath);
                    return;
                }

                var info = new MixERPExceptionInfo
                {
                    Message = ex.Message,
                    Details = ex.ToString(),
                    DBConstraintName = ex.DBConstraintName
                };

                context.Items[SessionKey] = ex;

                try
                {
                    session.SetString(SessionKey, JsonSerializer.Serialize(info));
                }
                catch (InvalidOperationException sessionException)
                {
                    Log.Warning(sessionException, "Exception object could not be added to session.");
                    return;
                }

                Log.Information("Exception object was added to session.");

                context.Response.Redirect(ResolveUrl(context, RuntimeErrorPath));
            }
        }

        /// <summary>
        ///     Reads the exception information stored in session by <see cref="Handle(MixERPException, HttpContext)" />.
        ///     Returns null when nothing was stored or no session is available.
        /// </summary>
        [CLSCompliant(false)]
        public static MixERPExceptionInfo GetFromSession(HttpContext context)
        {
            ISession session = context?.Features.Get<ISessionFeature>()?.Session;

            if (session == null)
            {
                return null;
            }

            string json = session.GetString(SessionKey);

            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            return JsonSerializer.Deserialize<MixERPExceptionInfo>(json);
        }

        private static string ResolveUrl(HttpContext context, string path)
        {
            if (path.StartsWith("~/", StringComparison.Ordinal))
            {
                return context.Request.PathBase.Add(new PathString(path.Substring(1))).ToString();
            }

            return path;
        }
    }
}