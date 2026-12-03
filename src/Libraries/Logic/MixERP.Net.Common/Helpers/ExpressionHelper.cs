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
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace MixERP.Net.Common.Helpers
{
    /// <summary>
    ///     Evaluates a C# expression by compiling it in memory (Roslyn replaces the .NET Framework CodeDom compiler).
    ///     SECURITY: the expression is compiled and executed with full trust — never pass untrusted input.
    /// </summary>
    public static class ExpressionHelper
    {
        private static readonly string[] ReferencedAssemblyNames =
        {
            "System.Runtime",
            "System.Private.CoreLib",
            "System.Private.Xml",
            "System.Xml",
            "System.Xml.ReaderWriter",
            "System.Data",
            "System.Data.Common",
            "System.ComponentModel.TypeConverter",
            "System.Collections",
            "System.Linq",
            "netstandard"
        };

        private static readonly Lazy<IReadOnlyList<MetadataReference>> References = new Lazy<IReadOnlyList<MetadataReference>>(LoadReferences);

        public static string Eval(string expression)
        {
            StringBuilder sourceBuilder = new StringBuilder("");
            sourceBuilder.Append("using System;\n");
            sourceBuilder.Append("using System.Xml;\n");
            sourceBuilder.Append("using System.Data;\n");

            sourceBuilder.Append("namespace CSCodeEvaler{ \n");
            sourceBuilder.Append("public class CSCodeEvaler{ \n");
            sourceBuilder.Append("public object EvalCode(){\n");
            sourceBuilder.Append("return " + expression + "; \n");
            sourceBuilder.Append("} \n");
            sourceBuilder.Append("} \n");
            sourceBuilder.Append("}\n");

            AssemblyLoadContext loadContext = null;

            try
            {
                SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(sourceBuilder.ToString());

                CSharpCompilation compilation = CSharpCompilation.Create(
                    "CSCodeEvaler_" + Guid.NewGuid().ToString("N"),
                    new[] { syntaxTree },
                    References.Value,
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

                using (MemoryStream ms = new MemoryStream())
                {
                    EmitResult results = compilation.Emit(ms);

                    if (!results.Success)
                    {
                        return string.Empty;
                    }

                    ms.Seek(0, SeekOrigin.Begin);

                    loadContext = new AssemblyLoadContext("CSCodeEvaler", true);
                    Assembly assembly = loadContext.LoadFromStream(ms);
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
            finally
            {
                if (loadContext != null)
                {
                    loadContext.Unload();
                }
            }

            return string.Empty;
        }

        private static IReadOnlyList<MetadataReference> LoadReferences()
        {
            string trusted = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty;

            List<MetadataReference> references = trusted
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Where(path => ReferencedAssemblyNames.Contains(Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase))
                .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
                .ToList();

            if (references.Count == 0)
            {
                // Single-file / trimmed hosts do not publish TRUSTED_PLATFORM_ASSEMBLIES: fall back to the core library location.
                string coreLibrary = typeof(object).Assembly.Location;

                if (!string.IsNullOrEmpty(coreLibrary))
                {
                    references.Add(MetadataReference.CreateFromFile(coreLibrary));
                }
            }

            return references;
        }
    }
}
