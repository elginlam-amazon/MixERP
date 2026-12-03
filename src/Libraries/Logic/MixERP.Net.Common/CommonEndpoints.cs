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
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.Common
{
    /// <summary>
    ///     HTTP endpoints contributed by MixERP.Net.Common. The host calls <c>app.MapCommonEmbeddedScripts()</c>.
    /// </summary>
    [CLSCompliant(false)]
    public static class CommonEndpoints
    {
        public const string EmbeddedScriptsPrefix = "/_mixerp/scripts";

        private const string AllowedAssemblyPrefix = "MixERP.";
        private const string AllowedResourceSuffix = ".js";

        /// <summary>
        ///     Maps <c>GET /_mixerp/scripts/{assembly}/{**resource}</c>, which serves a JavaScript file embedded in an
        ///     already-loaded MixERP.* assembly. Replaces WebResource.axd for scripts registered through
        ///     <see cref="JSUtility.AddJSReference" />. Anonymous access, as WebResource.axd allowed.
        /// </summary>
        public static IEndpointConventionBuilder MapCommonEmbeddedScripts(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            return endpoints.MapGet(EmbeddedScriptsPrefix + "/{assembly}/{**resource}", (HttpContext context, string assembly, string resource) =>
            {
                Assembly source = FindAssembly(assembly);

                if (source == null || !IsServableResource(source, resource))
                {
                    return Results.NotFound();
                }

                string script = JSUtility.GetEmbeddedScript(resource, source);

                context.Response.Headers.CacheControl = "public, max-age=86400";
                return Results.Text(script, "application/javascript");
            }).AllowAnonymous();
        }

        private static Assembly FindAssembly(string assemblyName)
        {
            if (string.IsNullOrWhiteSpace(assemblyName) || !assemblyName.StartsWith(AllowedAssemblyPrefix, StringComparison.Ordinal))
            {
                return null;
            }

            return AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => !a.IsDynamic && string.Equals(a.GetName().Name, assemblyName, StringComparison.Ordinal));
        }

        private static bool IsServableResource(Assembly assembly, string resource)
        {
            if (string.IsNullOrWhiteSpace(resource) || !resource.EndsWith(AllowedResourceSuffix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return assembly.GetManifestResourceNames().Contains(resource, StringComparer.Ordinal);
        }
    }
}
