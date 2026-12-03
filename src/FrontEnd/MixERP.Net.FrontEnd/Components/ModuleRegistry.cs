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
using System.Reflection;

namespace MixERP.Net.FrontEnd.Components
{
    /// <summary>
    ///     The module Razor class libraries whose routable components (module pages, <c>@page "/Modules/..."</c>) and
    ///     widgets the host discovers. Used by:
    ///     <list type="bullet">
    ///         <item><c>Routes.razor</c> → <c>Router AdditionalAssemblies</c>;</item>
    ///         <item><c>Program.cs</c> → <c>MapRazorComponents&lt;App&gt;().AddAdditionalAssemblies(...)</c>;</item>
    ///         <item><c>Program.cs</c> → <c>WidgetRegistry.RegisterAssemblies(...)</c> (Dashboard widgets).</item>
    ///     </list>
    /// </summary>
    public static class ModuleRegistry
    {
        // ===== MODULE WIRING POINT =====
        // Each module migration step adds its ProjectReference to MixERP.Net.FrontEnd.csproj and one entry here, e.g.
        //   typeof(MixERP.Net.Core.Modules.BackOffice.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.CRM.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.Finance.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.Inventory.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.Manufacturing.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.POS.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.Purchase.<SomeComponent>).Assembly,
        //   typeof(MixERP.Net.Core.Modules.Sales.<SomeComponent>).Assembly,
        // The host must build alone, so the list starts empty (no module project is referenced yet).
        public static readonly Assembly[] Assemblies =
        {
        };

        private static readonly ConcurrentDictionary<string, ModuleRegistration> Plugins = new ConcurrentDictionary<string, ModuleRegistration>(StringComparer.OrdinalIgnoreCase);

        // ===== MODULE WIRING POINT (optional plugin map) =====
        // Modules/Default.aspx loaded "~/Modules/" + path.Replace(".mix", "") + ".ascx" through Page.LoadControl. Module
        // components normally carry their own @page "/Modules/<Module>/<path>.mix" routes, which outrank the host's
        // catch-all "/Modules/{*path}" (Components/Pages/Modules/Default.razor). A module may instead (or additionally)
        // register a MixERPUserControl component for a legacy path here, at startup (Program.cs module wiring point):
        //   ModuleRegistry.Map("Sales/Entry/Delivery", typeof(MixERP.Net.Core.Modules.Sales.Entry.Delivery));
        //   ModuleRegistry.Map("Sales/Reports/X", typeof(...), "~/MixERPReportMaster.Master");   // with a master page
        // The catch-all host then renders it with the MasterPageId → layout mapping. The master page id comes from this
        // call or from the component's [MasterPage("...")] attribute (Shared Base); the other directive values from its
        // [ModuleControl(...)] attribute. The host never instantiates the component to read them.

        /// <summary>
        ///     Registers the component rendered by the <c>/Modules/{*path}</c> host for a legacy module path. Accepted forms:
        ///     <c>Sales/Entry/Delivery</c>, <c>/Modules/Sales/Entry/Delivery.mix</c>, <c>~/Modules/Sales/Entry/Delivery.ascx</c>.
        /// </summary>
        public static void Map(string path, Type componentType)
        {
            Map(path, componentType, null);
        }

        /// <summary>
        ///     Registers the component and the legacy master page (<c>MasterPageId</c>, e.g. <c>~/MixERPReportMaster.Master</c>)
        ///     the <c>/Modules/{*path}</c> host lays it out with. A null/empty id falls back to the component's
        ///     <c>[MasterPage]</c> attribute.
        /// </summary>
        public static void Map(string path, Type componentType, string masterPageId)
        {
            if (componentType == null)
            {
                throw new ArgumentNullException(nameof(componentType));
            }

            string key = NormalizePath(path);

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A module path is required.", nameof(path));
            }

            Plugins[key] = new ModuleRegistration(componentType, masterPageId);
        }

        /// <summary>
        ///     Returns the component registered for the route value <c>path</c> of <c>/Modules/{*path}</c>, or null.
        /// </summary>
        public static Type Resolve(string path)
        {
            string key = NormalizePath(path);

            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            ModuleRegistration registration;
            return Plugins.TryGetValue(key, out registration) ? registration.ComponentType : null;
        }

        /// <summary>
        ///     Returns the master page id given to <see cref="Map(string, Type, string)" /> for the path, or null.
        /// </summary>
        public static string ResolveMasterPageId(string path)
        {
            string key = NormalizePath(path);

            if (string.IsNullOrEmpty(key))
            {
                return null;
            }

            ModuleRegistration registration;
            return Plugins.TryGetValue(key, out registration) ? registration.MasterPageId : null;
        }

        private sealed class ModuleRegistration
        {
            public ModuleRegistration(Type componentType, string masterPageId)
            {
                this.ComponentType = componentType;
                this.MasterPageId = string.IsNullOrWhiteSpace(masterPageId) ? null : masterPageId;
            }

            public Type ComponentType { get; }

            public string MasterPageId { get; }
        }

        /// <summary>
        ///     Normalizes a module path to the form "Module/Folder/Name" (no ~, leading /, "Modules/" prefix, .mix or
        ///     .ascx extension; backslashes become slashes).
        /// </summary>
        public static string NormalizePath(string path)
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

            normalized = normalized.TrimStart('/');

            if (normalized.StartsWith("Modules/", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring("Modules/".Length);
            }

            //Default.aspx: path.Replace(".mix", "")
            normalized = normalized.Replace(".mix", "");

            if (normalized.EndsWith(".ascx", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - ".ascx".Length);
            }

            return normalized.TrimEnd('/');
        }
    }
}
