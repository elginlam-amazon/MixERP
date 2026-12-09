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
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     Issues the sign-in cookie. Replaces the FormsAuthenticationTicket that MixERPWebpage.SetAuthenticationTicket
    ///     created: the identity name is the global login id, which AppUsers reads back from User.Identity.Name.
    /// </summary>
    public static class AuthenticationTicket
    {
        /// <summary>Matches the 30 minute lifetime of the former forms authentication ticket.</summary>
        public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

        [CLSCompliant(false)]
        public static void SignIn(HttpContext context, long signInId, bool rememberMe)
        {
            if (context == null)
            {
                return;
            }

            ClaimsIdentity identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, signInId.ToString(CultureInfo.InvariantCulture))
            }, CookieAuthenticationDefaults.AuthenticationScheme);

            AuthenticationProperties properties = new AuthenticationProperties
            {
                IsPersistent = rememberMe
            };

            context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties)
                .GetAwaiter().GetResult();
        }

        [CLSCompliant(false)]
        public static void SignOut(HttpContext context)
        {
            if (context == null)
            {
                return;
            }

            context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).GetAwaiter().GetResult();
        }
    }
}
