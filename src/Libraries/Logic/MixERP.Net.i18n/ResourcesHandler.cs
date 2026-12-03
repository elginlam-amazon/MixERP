using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;

namespace MixERP.Net.i18n
{
    /// <summary>
    /// Serves the client-side resource dictionary (formerly the IHttpHandler registered for /Resources.js).
    /// Register with <see cref="ResourcesEndpointExtensions.MapI18nResources"/>.
    /// </summary>
    public class ResourcesHandler
    {
        #region Request handling

        public async Task ProcessRequestAsync(HttpContext context)
        {
            string culture = context.Request.Query["culture"];
            string script = this.GetScript(culture);

            context.Response.ContentType = "text/javascript; charset=utf-8";

            // Response.Cache.SetCacheability(HttpCacheability.Public) + SetMaxAge(24h).
            // SetLastModifiedFromFileDependencies/SetETagFromFileDependencies had no file dependencies, so emitted nothing.
            context.Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue
            {
                Public = true,
                MaxAge = new TimeSpan(24, 0, 0)
            };

            if (HttpMethods.IsHead(context.Request.Method))
            {
                context.Response.ContentLength = Encoding.UTF8.GetByteCount(script);
                return;
            }

            await context.Response.WriteAsync(script, Encoding.UTF8);
        }

        private string GetScript(string culture)
        {
            StringBuilder script = new StringBuilder();
            script.Append("var Resources = {");

            IEnumerable<LocalizedResource> resources = DbResources.GetLocalizationTable(culture);

            var resourceClassGroup = resources.GroupBy(r => r.ResourceClass)
                                .Select(group => group.ToList())
                                .ToList();

            foreach (var resourceClass in resourceClassGroup)
            {
                int i = 0;

                foreach (var resource in resourceClass)
                {
                    if (i == 0)
                    {
                        script.Append(resource.ResourceClass + ": {");

                    }

                    script.Append(resource.Key + ": function(){ return \"");
                    string localized = resource.Translated;

                    if (string.IsNullOrWhiteSpace(localized))
                    {
                        localized = resource.Original;
                    }

                    script.Append(System.Web.HttpUtility.JavaScriptStringEncode(localized));                    

                    script.Append("\";");
                    script.Append("},");
                    i++;
                }

                script.Append("},");
            }


            script.Append("};");

            return script.ToString();
        }
        #endregion
    }

    public static class ResourcesEndpointExtensions
    {
        /// <summary>
        /// Maps GET/HEAD /Resources.js (replaces the Web.config "JavascriptResources" handler). Anonymous, as before.
        /// </summary>
        public static IEndpointConventionBuilder MapI18nResources(this IEndpointRouteBuilder endpoints)
        {
            return endpoints.MapMethods("/Resources.js", new[] { "GET", "HEAD" }, context => new ResourcesHandler().ProcessRequestAsync(context));
        }
    }
}
