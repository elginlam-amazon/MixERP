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

using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Framework;
using MixERP.Net.FrontEnd.Base;
using MixERP.Net.i18n.Resources;
using Newtonsoft.Json;
using Serilog;

namespace MixERP.Net.FrontEnd.Services
{
    /// <summary>
    ///     Was Services/User.asmx (ScriptService, EnableSession). Mapped at /Services/User.asmx/Authenticate
    ///     (anonymous). Session values use the JSON text format of <c>SessionHelper.AddSessionKey</c>.
    /// </summary>
    [System.CLSCompliant(false)]
    public static class User
    {
        private const string ChallengeKey = "Challenge";
        private const string FirstStepsPendingKey = UserSessionSnapshot.FirstStepsPendingKey;

        public static async Task<string> Authenticate(string catalog, string username, string password, bool rememberMe,
            string language, int branchId, HttpContext context, ISession session)
        {
            //Was Thread.Sleep(this.GetDelay()).
            await Task.Delay(GetDelay(session)).ConfigureAwait(true);

            string challenge = Conversion.TryCastString(ReadSessionString(session, ChallengeKey));

            if (string.IsNullOrWhiteSpace(challenge))
            {
                return Titles.AccessIsDenied;
            }

            return await Login(catalog, branchId, username, password, language, rememberMe, challenge, context, session).ConfigureAwait(true);
        }

        private static int GetDelay(ISession session)
        {
            int attempts = PageUtility.InvalidPasswordAttempts(session);

            if (attempts > 3)
            {
                return attempts * 10000;
            }

            return 1000;
        }

        private static async Task<string> Login(string catalog, int officeId, string userName, string password, string culture,
            bool rememberMe, string challenge, HttpContext context, ISession session)
        {
            try
            {
                long globalLoginId = Data.Office.User.SignIn(catalog, officeId, userName, password, culture, rememberMe,
                    challenge, context);

                Log.Information("{UserName} signed in to office : #{OfficeId} from {IP}.", userName, officeId,
                    GetRemoteAddress(context));

                if (globalLoginId > 0)
                {
                    AppUsers.SetCurrentLogin(globalLoginId);
                    await MixERPWebpage.SetAuthenticationTicket(context, globalLoginId, rememberMe).ConfigureAwait(true);

                    //Session["FirstStepsPending"], read back by UserSessionSnapshot / MixERPMasterPage (JSON boolean).
                    session.SetString(FirstStepsPendingKey, JsonConvert.SerializeObject(MixERP.Net.FrontEnd.Application.FirstSteps.CheckIfPending(globalLoginId)));


                    return "OK";
                }

                LogInvalidSignIn(session);
                return Warnings.UserIdOrPasswordIncorrect;
            }
            catch (MixERPException ex)
            {
                Log.Warning("{UserName} could not sign in to office : #{OfficeId} from {IP}.", userName, officeId,
                    GetRemoteAddress(context));

                LogInvalidSignIn(session);
                return ex.Message;
            }
        }

        private static void LogInvalidSignIn(ISession session)
        {
            PageUtility.InvalidPasswordAttempts(session, 1);
        }

        /// <summary>
        ///     Was Request.ServerVariables["REMOTE_ADDR"].
        /// </summary>
        private static string GetRemoteAddress(HttpContext context)
        {
            IPAddress remote = context == null ? null : context.Connection.RemoteIpAddress;
            return remote == null ? string.Empty : remote.ToString();
        }

        /// <summary>
        ///     Reads a value written by <c>SessionHelper.AddSessionKey</c> (JSON text), or plain <c>SetString</c> text.
        /// </summary>
        private static string ReadSessionString(ISession session, string key)
        {
            string stored = session == null ? null : session.GetString(key);

            if (string.IsNullOrEmpty(stored))
            {
                return stored;
            }

            try
            {
                object value = JsonConvert.DeserializeObject(stored);
                return value == null ? null : value.ToString();
            }
            catch (JsonException)
            {
                return stored;
            }
        }
    }
}
