using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using System.Threading;

namespace MixERP.Net.i18n
{
    public class ResourceManager
    {
        private static bool supressException
        {
            get
            {
                string value = I18nConfiguration.TryGetAppSetting("SupressMissingResourceException");

                if (string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                return value.ToUpperInvariant().Equals("TRUE");
            }
        }

        public static string GetString(string resourceClass, string resourceKey, string cultureCode = null)
        {
            string result = TryGetResourceFromCache(resourceClass, resourceKey, cultureCode);

            if (result == null)
            {
                if (supressException)
                {
                    return resourceKey;
                }

                throw new MissingManifestResourceException("Resource " + resourceClass + "." + resourceKey + " was not found.");
            }

            return result;
        }

        public static string TryGetResourceFromCache(string resourceClass, string resourceKey, string cultureCode = null)
        {
            CultureInfo culture = Thread.CurrentThread.CurrentCulture;

            if (!string.IsNullOrWhiteSpace(cultureCode))
            {
                culture = new CultureInfo(cultureCode);
            }


            IDictionary<string, string> cache = CacheFactory.GetFromDefaultCacheByKey("Resources") as IDictionary<string, string>;


            if (cache == null || cache.Count.Equals(0))
            {
                InitializeResources();
                return TryGetResourceFromCache(resourceClass, resourceKey, cultureCode);
            }

            string cacheKey = resourceClass + "." + culture.Name + "." + resourceKey;
            string result;
            cache.TryGetValue(cacheKey, out result);

            if (result != null)
            {
                return result;
            }

            return GetFallBackResource(ref cache, culture, resourceClass, resourceKey);
        }

        private static string GetFallBackResource(ref IDictionary<string, string> cache, CultureInfo culture, string resourceClass, string resourceKey)
        {
            string cacheKey;
            string result;

            //Fall back to parent culture
            while (true)
            {
                if (!string.IsNullOrWhiteSpace(culture.Parent.Name))
                {
                    cacheKey = resourceClass + "." + culture.Parent.Name + "." + resourceKey;
                    cache.TryGetValue(cacheKey, out result);

                    if (result != null)
                    {
                        return result;
                    }

                    culture = culture.Parent;
                    continue;
                }
                break;
            }

            //Fall back to invariant culture
            cacheKey = resourceClass + "." + resourceKey;
            cache.TryGetValue(cacheKey, out result);

            return result;
        }


        private static void InitializeResources()
        {
            IDictionary<string, string> resources = DbResources.GetLocalizedResources();
            CacheFactory.AddToDefaultCache("Resources", resources);
        }
    }
}