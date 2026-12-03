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

using MixERP.Net.i18n.Resources;
using Serilog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Framework.Http;

namespace MixERP.Net.Common
{
    public static class PageUtility
    {
        private const string InvalidPasswordAttemptsKey = "InvalidPasswordAttempts";
        private const string AccessIsDeniedUrl = "~/Static/AccessIsDenied.html";

        /// <summary>
        ///     Shared client for <see cref="CleanUrl" /> (replaces the HEAD-only WebClient). One static instance avoids
        ///     socket exhaustion; this library has no DI container of its own.
        /// </summary>
        private static readonly HttpClient UrlValidationClient = new HttpClient();

        public static void AddMeta(ClientPageRegistry page, string name, string content)
        {
            if (page == null)
            {
                page = GetCurrentRegistry();
            }

            if (page == null)
            {
                return;
            }

            page.AddMeta(name, content);
        }

        private static string GetUserHostAddress()
        {
            HttpContext context = HttpContextProvider.Current;

            if (context == null || context.Connection.RemoteIpAddress == null)
            {
                return string.Empty;
            }

            return context.Connection.RemoteIpAddress.ToString();
        }

        /// <summary>
        ///     Browser identification for log messages. ASP.NET Core has no browser-capabilities database, so the raw
        ///     User-Agent header is logged instead.
        /// </summary>
        private static string GetBrowser()
        {
            HttpContext context = HttpContextProvider.Current;

            if (context == null)
            {
                return string.Empty;
            }

            return context.Request.Headers.UserAgent.ToString();
        }

        /// <summary>
        ///     Blocks a client that exceeded MaxInvalidPasswordAttempts by redirecting it to ~/Static/AccessIsDenied.html.
        ///     Unlike WebForms Response.Redirect, an ASP.NET Core redirect does not end the request: when this method
        ///     returns true the caller must stop processing (return) immediately.
        /// </summary>
        /// <returns>True if the request was redirected.</returns>
        [CLSCompliant(false)]
        public static bool CheckInvalidAttempts(HttpContext context, NavigationManager navigation = null)
        {
            if (context != null)
            {
                ISession session = GetSession(context);

                if (session == null)
                {
                    Log.Error("Session state is not available; the invalid sign-in attempt limit cannot be enforced. Register AddSession()/UseSession() in the host.");
                }

                int triedAttempts = InvalidPasswordAttempts(session);
                int allowedAttemps = Conversion.TryCastInteger(CommonConfiguration.TryGetAppSetting("MaxInvalidPasswordAttempts"));

                if (triedAttempts > 0)
                {
                    Log.Warning("{Count} of {Allowed} allowed invalid sign-in attempts from {Host}/{IP} using {Browser}.", triedAttempts, allowedAttemps, GetUserHostAddress(), GetUserIpAddress(), GetBrowser());
                }

                if (triedAttempts >= allowedAttemps)
                {
                    Log.Error("Disallowed access to {Host}/{IP} using {Browser}.", GetUserHostAddress(), GetUserIpAddress(), GetBrowser());

                    string url = ResolveAppRelativeUrl(context, AccessIsDeniedUrl);

                    if (navigation != null)
                    {
                        navigation.NavigateTo(url, true);
                    }
                    else
                    {
                        context.Response.Redirect(url);
                    }

                    return true;
                }
            }

            return false;
        }

        public static string MapPath(string path)
        {
            if (Path.IsPathRooted(path))
            {
                return PathHelper.NormalizePhysicalPath(path);
            }

            return CommonConfiguration.MapPath(path);
        }


        /// <summary>
        ///     Check if the input is a valid url.
        /// </summary>
        /// <param name="url">Url to validate.</param>
        /// <returns>
        ///     Returns input if it's a valid url. If the input is not a valid url, returns empty string.
        /// </returns>
        public static string CleanUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return string.Empty;
            }

            const string prefix = "http";

            if (url.Length < prefix.Length || url.Substring(0, prefix.Length) != prefix)
            {
                url = prefix + "://" + url;
            }

            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Head, url))
                {
                    using (HttpResponseMessage response = UrlValidationClient.Send(request))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            // WebClient threw a WebException for 4xx/5xx responses.
                            url = string.Empty;
                        }
                    }
                }
            }
            catch (HttpRequestException)
            {
                url = string.Empty;
            }
            catch (TaskCanceledException)
            {
                url = string.Empty;
            }
            catch (InvalidOperationException)
            {
                url = string.Empty;
            }
            catch (UriFormatException)
            {
                url = string.Empty;
            }

            return url;
        }

        /// <summary>
        ///     Depth-first search of a component/element tree for the node whose id equals <paramref name="id" />.
        ///     Blazor has no server control tree, so the caller supplies how to read a node's id and children.
        /// </summary>
        public static T FindControlIterative<T>(T root, string id, Func<T, string> idSelector, Func<T, IEnumerable<T>> childrenSelector) where T : class
        {
            if (root == null)
            {
                return null;
            }

            if (idSelector == null)
            {
                throw new ArgumentNullException(nameof(idSelector));
            }

            if (childrenSelector == null)
            {
                throw new ArgumentNullException(nameof(childrenSelector));
            }

            if (idSelector(root) == id)
            {
                return root;
            }

            IEnumerable<T> children = childrenSelector(root);

            if (children != null)
            {
                foreach (T c in children)
                {
                    T t = FindControlIterative(c, id, idSelector, childrenSelector);
                    if (t != null)
                    {
                        return t;
                    }
                }
            }

            return null;
        }

        public static string GetCurrentDomainName()
        {
            HttpContext context = HttpContextProvider.Current;

            if (context == null)
            {
                return string.Empty;
            }

            string scheme = context.Request.Scheme;
            string url = scheme + "://" + context.Request.Host.Host;

            int port = context.Request.Host.Port ?? (string.Equals(scheme, "https", StringComparison.OrdinalIgnoreCase) ? 443 : 80);

            if (port != 80)
            {
                url += ":" + port.ToString(CultureInfo.InvariantCulture);
            }

            return url;
        }

        [CLSCompliant(false)]
        public static string GetCurrentPageUrl(HttpContext context)
        {
            if (context == null)
            {
                return string.Empty;
            }

            return context.Request.PathBase.Add(context.Request.Path).Value ?? string.Empty;
        }

        [CLSCompliant(false)]
        public static string GetCurrentPageUrl(NavigationManager navigation)
        {
            if (navigation == null)
            {
                return string.Empty;
            }

            return new Uri(navigation.Uri).AbsolutePath;
        }

        public static string GetUserIpAddress()
        {
            HttpContext context = HttpContextProvider.Current;

            if (context != null)
            {
                string ip = context.Request.Headers["X-Forwarded-For"].ToString();
                if (!string.IsNullOrEmpty(ip))
                {
                    string[] ipRange = ip.Split(',');
                    ip = ipRange[0];
                }
                else
                {
                    IPAddress remote = context.Connection.RemoteIpAddress;
                    ip = remote == null ? string.Empty : remote.ToString();
                }
                return ip.Trim();
            }

            return string.Empty;
        }

        [CLSCompliant(false)]
        public static int InvalidPasswordAttempts(ISession session, int increment = 0)
        {
            if (session == null)
            {
                return 0;
            }

            int retVal = 0;
            byte[] stored;

            if (!session.TryGetValue(InvalidPasswordAttemptsKey, out stored) || stored == null)
            {
                retVal = retVal + increment;
                session.SetInt32(InvalidPasswordAttemptsKey, retVal);
            }
            else
            {
                retVal = ReadStoredInteger(session, stored) + increment;
                session.SetInt32(InvalidPasswordAttemptsKey, retVal);
            }


            if (increment > 0)
            {
                Log.Warning("{Count} Invalid attempt to sign in from {Host}/{IP} using {Browser}.", retVal, GetUserHostAddress(), GetUserIpAddress(), GetBrowser());
            }

            return retVal;
        }

        [CLSCompliant(false)]
        public static bool IsLocalUrl(Uri url, HttpContext context)
        {
            if (context == null)
            {
                return false;
            }

            try
            {
                Uri current = new Uri(UriHelper.GetEncodedUrl(context.Request));
                Uri requested = new Uri(current, url);

                if (requested.Host == context.Request.Host.Host)
                {
                    return true;
                }
            }
            catch (InvalidOperationException)
            {
                //
            }
            catch (UriFormatException)
            {
                //
            }

            return false;
        }

        /// <summary>
        ///     Request.IsLocal semantics: the remote address is a loopback address or equals the local address.
        /// </summary>
        [CLSCompliant(false)]
        public static bool IsLocalhost(HttpContext context)
        {
            if (context == null)
            {
                return false;
            }

            IPAddress remote = context.Connection.RemoteIpAddress;

            if (remote == null)
            {
                return false;
            }

            if (IPAddress.IsLoopback(remote))
            {
                return true;
            }

            IPAddress local = context.Connection.LocalIpAddress;
            return local != null && remote.Equals(local);
        }

        /// <returns>True if the request was redirected (the caller must stop processing).</returns>
        [CLSCompliant(false)]
        public static bool RefreshPage(HttpContext context)
        {
            if (context != null)
            {
                context.Response.Redirect(GetCurrentPageUrl(context));
                return true;
            }

            return false;
        }

        [CLSCompliant(false)]
        public static void RefreshPage(NavigationManager navigation)
        {
            if (navigation != null)
            {
                navigation.NavigateTo(new Uri(navigation.Uri).AbsolutePath, true);
            }
        }

        public static void RegisterJavascript(string key, string javaScript, ClientPageRegistry page, bool addScriptTags)
        {
            if (page == null)
            {
                page = GetCurrentRegistry();
            }

            if (page == null)
            {
                throw new InvalidOperationException(Warnings.CouldNotRegisterJavascript);
            }

            string markup = javaScript;

            if (addScriptTags)
            {
                markup = "<script type=\"text/javascript\">" + javaScript + "</script>";
            }

            page.RegisterStartupScript(key, markup);
        }

        [CLSCompliant(false)]
        public static string ResolveAbsoluteUrl(HttpContext context, string relativeUrl)
        {
            if (context != null)
            {
                return context.Request.Scheme + "://" + context.Request.Host.ToUriComponent() + ResolveAppRelativeUrl(context, relativeUrl);
            }
            return relativeUrl;
        }

        public static string ResolveUrl(string relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl))
            {
                return string.Empty;
            }

            return ResolveAppRelativeUrl(HttpContextProvider.Current, relativeUrl);
        }

        /// <summary>
        ///     Resolves an application-relative URL ("~/x") against the request path base, as Control.ResolveUrl did.
        ///     Any other URL is returned unchanged.
        /// </summary>
        /// <remarks>
        ///     Without a request (interactive Blazor rendering) the path base configured through
        ///     <see cref="CommonConfiguration.Configure(Microsoft.Extensions.Configuration.IConfiguration, string, string)" /> is
        ///     used; when none is configured the URL is returned unchanged.
        /// </remarks>
        internal static string ResolveAppRelativeUrl(HttpContext context, string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return url;
            }

            if (url == "~" || url.StartsWith("~/", StringComparison.Ordinal))
            {
                string pathBase;

                if (context != null)
                {
                    pathBase = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : string.Empty;
                }
                else
                {
                    pathBase = CommonConfiguration.ConfiguredPathBase;

                    if (pathBase == null)
                    {
                        return url;
                    }
                }

                return pathBase.TrimEnd('/') + (url.Length == 1 ? "/" : url.Substring(1));
            }

            return url;
        }

        internal static ClientPageRegistry GetCurrentRegistry()
        {
            HttpContext context = HttpContextProvider.Current;

            if (context == null || context.RequestServices == null)
            {
                return null;
            }

            return context.RequestServices.GetService<ClientPageRegistry>();
        }

        internal static ISession GetSession(HttpContext context)
        {
            if (context == null)
            {
                return null;
            }

            ISessionFeature feature = context.Features.Get<ISessionFeature>();
            return feature == null ? null : feature.Session;
        }

        private static int ReadStoredInteger(ISession session, byte[] stored)
        {
            if (stored.Length == 4)
            {
                return session.GetInt32(InvalidPasswordAttemptsKey) ?? 0;
            }

            // Value written as text (e.g. through SessionHelper).
            string text = Encoding.UTF8.GetString(stored).Trim('"');
            return Conversion.TryCastInteger(text);
        }
    }
}
