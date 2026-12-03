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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MixERP.Net.Framework.Controls;
using Serilog;

namespace MixERP.Net.FrontEnd.Base
{
    /// <summary>
    ///     Resolves a legacy widget source path (<c>core.widgets.widget_source</c>) to the <see cref="MixERPWidget" />
    ///     component type carrying a matching <see cref="WidgetSourceAttribute" />. Replaces <c>Page.LoadControl(path)</c>.
    ///     <para>
    ///         Paths are compared case-insensitively, ignoring a leading <c>~</c> and normalizing <c>\</c> to <c>/</c>.
    ///         The registry scans the explicitly registered assemblies (host: <c>WidgetRegistry.RegisterAssemblies(ModuleRegistry.Assemblies)</c>)
    ///         and every assembly loaded in the AppDomain; results are cached and the index is rebuilt when new
    ///         assemblies were registered or loaded.
    ///     </para>
    /// </summary>
    public static class WidgetRegistry
    {
        private static readonly object SyncRoot = new object();
        private static readonly HashSet<Assembly> RegisteredAssemblies = new HashSet<Assembly>();
        private static readonly ConcurrentDictionary<string, Type> ResolvedCache = new ConcurrentDictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, Type> index;
        private static int indexedAssemblyCount = -1;

        /// <summary>
        ///     Registers an assembly that contains widget components (e.g. a module RCL).
        /// </summary>
        public static void RegisterAssembly(Assembly assembly)
        {
            if (assembly == null)
            {
                return;
            }

            lock (SyncRoot)
            {
                if (RegisteredAssemblies.Add(assembly))
                {
                    index = null;
                    ResolvedCache.Clear();
                }
            }
        }

        public static void RegisterAssemblies(IEnumerable<Assembly> assemblies)
        {
            if (assemblies == null)
            {
                return;
            }

            foreach (Assembly assembly in assemblies)
            {
                RegisterAssembly(assembly);
            }
        }

        /// <summary>
        ///     Returns the widget component type registered for the legacy path, or null when none matches.
        /// </summary>
        public static Type Resolve(string widgetSource)
        {
            string key = Normalize(widgetSource);

            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            Type type;

            if (ResolvedCache.TryGetValue(key, out type))
            {
                return type;
            }

            Dictionary<string, Type> current = GetIndex(false);

            if (!current.TryGetValue(key, out type))
            {
                //Assemblies may have been loaded since the index was built.
                current = GetIndex(true);
                current.TryGetValue(key, out type);
            }

            if (type != null)
            {
                ResolvedCache[key] = type;
            }
            else
            {
                Log.Warning("No widget component is registered for the widget source {WidgetSource}.", widgetSource);
            }

            return type;
        }

        /// <summary>
        ///     All known legacy widget paths (normalized) and their component types.
        /// </summary>
        public static IReadOnlyDictionary<string, Type> GetAll()
        {
            return new Dictionary<string, Type>(GetIndex(false), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Normalizes a legacy virtual path: trims, converts <c>\</c> to <c>/</c>, removes a leading <c>~</c> and
        ///     ensures a leading <c>/</c>.
        /// </summary>
        public static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            string normalized = path.Trim().Replace('\\', '/');

            if (normalized.StartsWith("~", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(1);
            }

            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = "/" + normalized;
            }

            return normalized;
        }

        private static Dictionary<string, Type> GetIndex(bool rebuildIfAssembliesChanged)
        {
            lock (SyncRoot)
            {
                Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();

                if (index == null || (rebuildIfAssembliesChanged && loaded.Length != indexedAssemblyCount))
                {
                    index = BuildIndex(RegisteredAssemblies.Concat(loaded).Distinct());
                    indexedAssemblyCount = loaded.Length;
                }

                return index;
            }
        }

        private static Dictionary<string, Type> BuildIndex(IEnumerable<Assembly> assemblies)
        {
            var result = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

            foreach (Assembly assembly in assemblies)
            {
                if (assembly.IsDynamic)
                {
                    continue;
                }

                foreach (Type type in GetLoadableTypes(assembly))
                {
                    if (type == null || !type.IsClass || type.IsAbstract || !typeof(MixERPWidget).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    foreach (WidgetSourceAttribute attribute in type.GetCustomAttributes<WidgetSourceAttribute>(false))
                    {
                        string key = Normalize(attribute.LegacyPath);

                        if (string.IsNullOrEmpty(key))
                        {
                            continue;
                        }

                        Type existing;
                        if (result.TryGetValue(key, out existing) && existing != type)
                        {
                            Log.Warning("Widget source {WidgetSource} is declared by both {First} and {Second}; the first one is used.", key, existing, type);
                            continue;
                        }

                        result[key] = type;
                    }
                }
            }

            return result;
        }

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t != null);
            }
        }
    }
}
