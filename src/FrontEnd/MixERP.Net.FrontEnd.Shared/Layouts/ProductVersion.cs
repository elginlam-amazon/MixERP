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

using System.Linq;
using System.Reflection;

namespace MixERP.Net.FrontEnd
{
    /// <summary>
    ///     The masters' GetProductVersion(). It read Assembly.GetExecutingAssembly() — the FrontEnd host assembly. The
    ///     layouts now live in the Shared library, so the host is reached through Assembly.GetEntryAssembly(), falling
    ///     back to the Shared assembly (both carry AssemblyInformationalVersion "1.2.0.1 RC").
    /// </summary>
    internal static class ProductVersion
    {
        internal static string Get()
        {
            AssemblyInformationalVersionAttribute attribute = Find(Assembly.GetEntryAssembly());

            if (attribute == null)
            {
                attribute = (AssemblyInformationalVersionAttribute)typeof(ProductVersion).Assembly
                    .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), true)
                    .Single();
            }

            return attribute.InformationalVersion;
        }

        private static AssemblyInformationalVersionAttribute Find(Assembly assembly)
        {
            if (assembly == null)
            {
                return null;
            }

            return assembly
                .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), true)
                .Cast<AssemblyInformationalVersionAttribute>()
                .SingleOrDefault();
        }
    }
}
