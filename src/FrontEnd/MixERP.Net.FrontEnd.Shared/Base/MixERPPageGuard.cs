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
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using MixERP.Net.ApplicationState;
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Extensions;
using MixERP.Net.Framework.Http;
using Serilog;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     The page-level checks of the legacy <c>MixERPWebpage</c> (InitializeCulture + OnInit), shared by the
    ///     Blazor <see cref="MixERPWebpage" /> and <see cref="MixERPUserControl" /> bases so both run one implementation.
    ///     <para>
    ///         Every method that can redirect returns <c>true</c> when it issued a navigation; the caller must stop
    ///         processing then (WebForms <c>Response.Redirect</c>/<c>Server.Transfer</c> ended the request).
    ///     </para>
    ///     <para>
    ///         <c>ssrContext</c> is the component's cascading <see cref="HttpContext" />: non-null only during static SSR
    ///         and prerendering, i.e. when the response (cookies, redirect) can still be written. In an interactive
    ///         circuit it is null and the request context comes from <see cref="HttpContextProvider.Current" />.
    ///     </para>
    /// </summary>
    [CLSCompliant(false)]
    public static class MixERPPageGuard
    {
        /// <summary>
        ///     The Forms authentication <c>loginUrl</c> of the legacy Web.config.
        /// </summary>
        public const string LoginUrl = "~/SignIn.aspx";

        /// <summary>
        ///     The sign-out endpoint used to clear the authentication cookie from an interactive circuit.
        /// </summary>
        public const string SignOutUrl = "~/Site/Account/SignOut.aspx";

        public const string AccessIsDeniedUrl = "~/Site/AccessIsDenied.aspx";

        public const string RestrictedTransactionModeUrl = "~/Site/Exceptions/RestrictedTransactionMode.aspx";

        /// <summary>
        ///     Runs <c>InitializeCulture</c> (SetCulture) and <c>OnInit</c> of the legacy MixERPWebpage, in order:
        ///     culture → (first initialization) login / LoginId==0 re-login → force-logoff flags.
        /// </summary>
        /// <param name="ssrContext">The cascading HttpContext (static SSR / prerender only), or null.</param>
        /// <param name="navigation">The component's NavigationManager.</param>
        /// <param name="skipLoginCheck">MixERPWebpage.SkipLoginCheck.</param>
        /// <param name="isFirstInitialization">The Blazor equivalent of <c>!IsPostBack</c>.</param>
        /// <returns>True when a redirect was issued (stop rendering).</returns>
        public static async Task<bool> RunPageChecksAsync(HttpContext ssrContext, NavigationManager navigation, bool skipLoginCheck, bool isFirstInitialization = true)
        {
            SetCulture();

            HttpContext context = ssrContext ?? HttpContextProvider.Current;

            if (isFirstInitialization)
            {
                if (IsAuthenticated(context))
                {
                    if (AppUsers.GetCurrent().View.LoginId.ToLong().Equals(0))
                    {
                        AppUsers.SetCurrentLogin();
                        if (AppUsers.GetCurrent().View.LoginId.ToLong().Equals(0))
                        {
                            if (await RequestLoginPageAsync(ssrContext, navigation).ConfigureAwait(true))
                            {
                                return true;
                            }
                        }
                    }
                }
                else
                {
                    if (!skipLoginCheck)
                    {
                        if (await RequestLoginPageAsync(ssrContext, navigation).ConfigureAwait(true))
                        {
                            return true;
                        }
                    }
                }
            }

            return await CheckForceLogOffFlagsAsync(ssrContext, navigation).ConfigureAwait(true);
        }

        /// <summary>
        ///     The re-login half of the legacy <c>OnInit</c> (<c>Request.IsAuthenticated</c> and
        ///     <c>AppUsers.GetCurrent().View.LoginId == 0</c> → <c>AppUsers.SetCurrentLogin()</c>), without the redirect.
        ///     Repopulates the per-login cache entry after an application restart or a cache eviction, so that everything
        ///     rendered before the page's own checks (the layouts' Page_Load / RegisterJavascript, the request culture)
        ///     sees the signed-in user. Runs in the host's culture middleware (every authenticated request) and at the
        ///     start of every layout (<see cref="MixERPMasterPage" />). The page-level checks still run afterwards and
        ///     redirect to the login page when the login could not be restored.
        /// </summary>
        /// <returns>True when the cache holds a login view for the signed-in user (after the re-login).</returns>
        public static bool EnsureCurrentLogin(HttpContext context)
        {
            if (!IsAuthenticated(context))
            {
                return false;
            }

            long globalLoginId;

            if (!long.TryParse(context.User.Identity.Name, NumberStyles.Integer, CultureInfo.InvariantCulture, out globalLoginId) || globalLoginId <= 0)
            {
                return false;
            }

            if (AppUsers.GetCurrent(globalLoginId).View.LoginId.ToLong().Equals(0))
            {
                Log.Verbose("The login #{GlobalLoginId} is not cached; restoring it.", globalLoginId);
                AppUsers.SetCurrentLogin(globalLoginId);
            }

            return !AppUsers.GetCurrent(globalLoginId).View.LoginId.ToLong().Equals(0);
        }

        /// <summary>
        ///     Request.IsAuthenticated.
        /// </summary>
        public static bool IsAuthenticated(HttpContext context)
        {
            return context != null && context.User != null && context.User.Identity != null &&
                   context.User.Identity.IsAuthenticated;
        }

        /// <summary>
        ///     Signs the user off and sends the browser to the login page with a ReturnUrl of the current page.
        ///     <list type="bullet">
        ///         <item>SSR/prerender: authentication cookie sign-out (other cookies are kept, as before), redirect to <c>/SignIn.aspx?ReturnUrl=</c>.</item>
        ///         <item>
        ///             Interactive circuit (no response to write): full-page navigation to
        ///             <c>/Site/Account/SignOut.aspx?ReturnUrl=</c>, which clears the cookie and redirects to the login page.
        ///         </item>
        ///     </list>
        /// </summary>
        /// <returns>True when a redirect was issued (the current page is not the login page).</returns>
        public static async Task<bool> RequestLoginPageAsync(HttpContext ssrContext, NavigationManager navigation)
        {
            bool canWriteResponse = ssrContext != null && !ssrContext.Response.HasStarted;

            if (canWriteResponse)
            {
                await ssrContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme).ConfigureAwait(true);
            }

            Log.Information("User {UserName} was signed off.", AppUsers.GetCurrent().View.UserName);

            if (canWriteResponse)
            {
                //The legacy loop removed every cookie from the server-side Request.Cookies collection only (it never
                //expired a browser cookie): the session, antiforgery and other cookies survived the redirect. The
                //request cookie collection is read-only here and nothing reads it after the redirect, so only the
                //authentication cookie is removed (SignOutAsync above) and the cookie names are logged as before.
                Log.Debug("Clearing Http Cookies.");
                foreach (string cookie in ssrContext.Request.Cookies.Keys.ToList())
                {
                    Log.Verbose("Cleared cookie: {Cookie}.", cookie);
                }
            }

            string currentPage = GetCurrentPage(ssrContext ?? HttpContextProvider.Current, navigation);
            Log.Verbose("Current page is {CurrentPage}.", currentPage);

            string loginUrl = PageUtility.ResolveUrl(LoginUrl);

            if (currentPage != loginUrl)
            {
                string target = canWriteResponse
                    ? loginUrl + "?ReturnUrl=" + currentPage
                    : PageUtility.ResolveUrl(SignOutUrl) + "?ReturnUrl=" + currentPage;

                Log.Information("Redirected to login page.");
                Navigate(ssrContext, navigation, target);
                return true;
            }

            return false;
        }

        /// <summary>
        ///     Redirects to the application root ("~/").
        /// </summary>
        public static void RedirectToRootPage(HttpContext ssrContext, NavigationManager navigation)
        {
            Log.Debug("Redirecting to '/' root page.");
            Navigate(ssrContext, navigation, PageUtility.ResolveUrl("~/"));
        }

        /// <summary>
        ///     Issues the authentication cookie (replaces the FormsAuthenticationTicket): Name = signInId (invariant),
        ///     issued now, expires in 30 minutes, persistent when rememberMe. The cookie name/path/domain come from the
        ///     host's cookie authentication options. Must be called before the response starts.
        /// </summary>
        public static async Task SetAuthenticationTicketAsync(HttpContext context, long signInId, bool rememberMe)
        {
            if (context == null)
            {
                return;
            }

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, signInId.ToString(CultureInfo.InvariantCulture))
            }, CookieAuthenticationDefaults.AuthenticationScheme);

            DateTimeOffset now = DateTimeOffset.UtcNow;

            var properties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                IssuedUtc = now,
                ExpiresUtc = now.AddMinutes(30)
            };

            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties).ConfigureAwait(false);
        }

        /// <summary>
        ///     Applies the signed-in user's culture (LoginView.Culture) to the current thread and as the default
        ///     thread culture, exactly as the legacy page did.
        /// </summary>
        public static void SetCulture()
        {
            var logins = AppUsers.GetCurrent();

            if (logins == null || logins.View == null)
            {
                return;
            }

            string cultureName = logins.View.Culture;

            if (string.IsNullOrWhiteSpace(cultureName))
            {
                return;
            }

            CultureInfo culture = new CultureInfo(cultureName);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        /// <summary>
        ///     Requests the login page when an EOD forced log-off timestamp of the user's office lies between the
        ///     user's login time and now.
        /// </summary>
        /// <returns>True when a redirect was issued.</returns>
        public static async Task<bool> CheckForceLogOffFlagsAsync(HttpContext ssrContext, NavigationManager navigation)
        {
            int officeId = AppUsers.GetCurrent().View.OfficeId.ToInt();
            Collection<FrequencyDates> applicationDates =
                Dates.GetFrequencyDates(AppUsers.GetCurrentUserDB());

            if (applicationDates != null)
            {
                FrequencyDates model = applicationDates.FirstOrDefault(c => c.OfficeId.Equals(officeId));

                if (model != null)
                {
                    if (model.ForcedLogOffTimestamp != null && !model.ForcedLogOffTimestamp.Equals(DateTime.MinValue))
                    {
                        if (model.ForcedLogOffTimestamp <= DateTime.Now &&
                            model.ForcedLogOffTimestamp >= AppUsers.GetCurrent().View.LoginDateTime)
                        {
                            return await RequestLoginPageAsync(ssrContext, navigation).ConfigureAwait(true);
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        ///     Full-page navigation (Response.Redirect / Server.Transfer replacement). Uses the NavigationManager
        ///     (static SSR turns it into a redirect response; a circuit performs a forced browser load), or a plain
        ///     response redirect when no NavigationManager is available.
        /// </summary>
        public static void Navigate(HttpContext ssrContext, NavigationManager navigation, string url)
        {
            if (navigation != null)
            {
                navigation.NavigateTo(url, true);
                return;
            }

            HttpContext context = ssrContext ?? HttpContextProvider.Current;

            if (context != null && !context.Response.HasStarted)
            {
                context.Response.Redirect(url);
                return;
            }

            Log.Warning("Could not redirect to {Url}: no NavigationManager and the response has already started.", url);
        }

        /// <summary>
        ///     Request.Url.AbsolutePath of the current page (path base included, URL-escaped).
        /// </summary>
        public static string GetCurrentPage(HttpContext context, NavigationManager navigation)
        {
            if (navigation != null)
            {
                try
                {
                    return new Uri(navigation.Uri).AbsolutePath;
                }
                catch (InvalidOperationException)
                {
                    // NavigationManager not initialized (e.g. outside a component render); use the request.
                }
            }

            if (context != null)
            {
                return context.Request.PathBase.Add(context.Request.Path).ToUriComponent();
            }

            return string.Empty;
        }
    }
}
