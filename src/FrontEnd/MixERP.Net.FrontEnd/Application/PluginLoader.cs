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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.AspNetCore.Mvc.ApplicationParts;

namespace MixERP.Net.FrontEnd.Application
{
    /// <summary>
    ///     ASP.NET on .NET Framework loaded every assembly in bin\ at start-up, and MixERP relies on that: checklists
    ///     (FirstStep) and currency converters are discovered through AppDomain.CurrentDomain.GetAssemblies(), and the
    ///     module script services were picked up from the module assemblies. .NET 10 loads assemblies lazily, so the
    ///     MixERP assemblies next to the host are loaded explicitly here.
    /// </summary>
    internal static class PluginLoader
    {
        private const string AssemblyPrefix = "MixERP.Net.";

        internal static IEnumerable<Assembly> LoadMixERPAssemblies()
        {
            List<Assembly> assemblies = new List<Assembly>();

            foreach (string path in Directory.GetFiles(AppContext.BaseDirectory, AssemblyPrefix + "*.dll"))
            {
                AssemblyName name = AssemblyName.GetAssemblyName(path);
                Assembly loaded = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => string.Equals(a.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase));

                assemblies.Add(loaded ?? AssemblyLoadContext.Default.LoadFromAssemblyName(name));
            }

            return assemblies;
        }

        /// <summary>Registers every MixERP assembly that contains controllers (former ASMX services) as an application part.</summary>
        internal static void AddApplicationParts(ApplicationPartManager manager)
        {
            foreach (Assembly assembly in LoadMixERPAssemblies())
            {
                bool registered = manager.ApplicationParts.OfType<AssemblyPart>()
                    .Any(p => string.Equals(p.Assembly.GetName().Name, assembly.GetName().Name, StringComparison.OrdinalIgnoreCase));

                if (!registered && ReferencesMvc(assembly))
                {
                    manager.ApplicationParts.Add(new AssemblyPart(assembly));
                }
            }
        }

        private static bool ReferencesMvc(Assembly assembly)
        {
            return assembly.GetReferencedAssemblies()
                .Any(r => r.Name != null && r.Name.StartsWith("Microsoft.AspNetCore.Mvc", StringComparison.Ordinal));
        }
    }
}
