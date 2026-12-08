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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace MixERP.Net.Common.Helpers
{
    public static class ExpressionHelper
    {
        /// <summary>
        ///     Compiles and runs a C# expression in memory and returns its value as a string,
        ///     or an empty string when the expression does not compile or fails.
        /// </summary>
        /// <remarks>
        ///     The .NET Framework version compiled with CodeDom (CSharpCodeProvider), which modern .NET does not
        ///     support. The same source is now compiled with Roslyn. System.Windows.Forms and System.Data.SqlClient
        ///     are not part of modern .NET, so their using directives are no longer added to the generated code.
        /// </remarks>
        public static string Eval(string expression)
        {
            StringBuilder sourceBuilder = new StringBuilder("");
            sourceBuilder.Append("using System;\n");
            sourceBuilder.Append("using System.Xml;\n");
            sourceBuilder.Append("using System.Data;\n");
            sourceBuilder.Append("using System.Drawing;\n");

            sourceBuilder.Append("namespace CSCodeEvaler{ \n");
            sourceBuilder.Append("public class CSCodeEvaler{ \n");
            sourceBuilder.Append("public object EvalCode(){\n");
            sourceBuilder.Append("return " + expression + "; \n");
            sourceBuilder.Append("} \n");
            sourceBuilder.Append("} \n");
            sourceBuilder.Append("}\n");

            try
            {
                CSharpCompilation compilation = CSharpCompilation.Create("CSCodeEvaler" + Guid.NewGuid().ToString("N"),
                    new[] {CSharpSyntaxTree.ParseText(sourceBuilder.ToString())}, GetReferences(),
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

                using (MemoryStream stream = new MemoryStream())
                {
                    if (!compilation.Emit(stream).Success)
                    {
                        return string.Empty;
                    }

                    Assembly assembly = Assembly.Load(stream.ToArray());
                    object assemblyInstance = assembly.CreateInstance("CSCodeEvaler.CSCodeEvaler");

                    if (assemblyInstance == null)
                    {
                        return string.Empty;
                    }

                    Type assemblyInstanceType = assemblyInstance.GetType();
                    MethodInfo info = assemblyInstanceType.GetMethod("EvalCode");

                    object output = info.Invoke(assemblyInstance, null);
                    return output.ToString();
                }
            }
            catch
            {
                //Swallow
            }

            return string.Empty;
        }

        /// <summary>
        ///     The framework assemblies of the running application (the CodeDom version referenced
        ///     system.dll, system.xml.dll, system.data.dll and system.drawing.dll).
        /// </summary>
        private static IEnumerable<MetadataReference> GetReferences()
        {
            string trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;

            IEnumerable<string> paths;

            if (string.IsNullOrEmpty(trustedAssemblies))
            {
                // .NET Framework: the same assemblies the CodeDom version referenced, plus the ones already loaded.
                paths = new[] {typeof(object), typeof(Uri), typeof(System.Xml.XmlDocument), typeof(System.Data.DataTable), typeof(System.Drawing.Point)}
                    .Select(t => t.Assembly)
                    .Concat(AppDomain.CurrentDomain.GetAssemblies())
                    .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                    .Select(a => a.Location);
            }
            else
            {
                paths = trustedAssemblies.Split(Path.PathSeparator);
            }

            return paths.Where(p => !string.IsNullOrEmpty(p)).Distinct().Select(p => (MetadataReference) MetadataReference.CreateFromFile(p));
        }
    }
}
