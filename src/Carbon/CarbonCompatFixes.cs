using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// What Carbon's conversion of an extension built for Oxide leaves undone, finished after it.
    /// Carbon's Oxide package points an extension's Oxide types at its own, but three kinds of
    /// reference keep failing when the extension runs:
    ///   - attributes name the types of their arguments as text, with the assembly:
    ///     "Newtonsoft.Json.NullValueHandling, Oxide.References". Extensions built for Oxide got
    ///     Newtonsoft from Oxide.References, which Carbon does not have: Newtonsoft fails to read
    ///     the attribute ("'NullValueHandling' property specified was not found"). They are
    ///     pointed at Newtonsoft.Json, as Carbon does for the other references to Newtonsoft;
    ///   - Oxide.Core.Event and its generic forms become types nested in Carbon's OxideEvents,
    ///     but keep the namespace Oxide.Core, which a nested type does not have: "Could not load
    ///     type 'Oxide.Core.Event`2' from assembly 'Carbon.Oxide'". The namespace is cleared on
    ///     every nested type reference. The engine already takes the event types out of the calls
    ///     that add a handler: this covers every other use of them;
    ///   - a field is read through the class Oxide declared it in (CSharpPlugin.lang), which
    ///     Carbon maps to a class that inherits it: .NET does not look for a field in the base
    ///     classes ("Field not found: 'Oxide.Plugins.RustPlugin.lang'"). The reference is moved
    ///     to the class that declares the field.
    /// None of this can be done in the file the converter writes: on Oxide those names are
    /// right. It is done here, on Carbon only, after Carbon's own converters.
    /// </summary>
    internal static class CarbonCompatFixes
    {
        /// <summary>The assembly that held Newtonsoft for extensions built for Oxide.</summary>
        private const string OxideReferences = "Oxide.References";

        /// <summary>
        /// The extension as Carbon converted it, with what it left undone finished; or null when
        /// nothing needed it. Never throws: a failure leaves Carbon's result as it is.
        /// </summary>
        /// <param name="name">The extension's file name, for the log.</param>
        /// <param name="raw">The bytes after Carbon's converters.</param>
        /// <returns>The fixed bytes, or null to keep <paramref name="raw"/>.</returns>
        public static byte[] Apply(string name, byte[] raw)
        {
            try
            {
                using (var resolver = NewResolver())
                using (var module = ModuleDefinition.ReadModule(new MemoryStream(raw),
                           new ReaderParameters { AssemblyResolver = resolver, InMemory = true }))
                {
                    var attributes = FixAttributeTypes(module);
                    var nested = FixNestedNamespaces(module);
                    var fields = FixInheritedFields(module);
                    if (attributes + nested + fields == 0)
                    {
                        return null;
                    }

                    using (var output = new MemoryStream())
                    {
                        module.Write(output);
                        PortLog.Info(name + ": after Carbon's conversion, " + attributes + " attribute types pointed at"
                            + " Newtonsoft.Json, " + nested + " nested types and " + fields
                            + " inherited fields fixed, where Carbon's conversion stops short");
                        return output.ToArray();
                    }
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not finish Carbon's conversion of " + name + ", loaded as Carbon converted it", exception);
                return null;
            }
        }

        /// <summary>
        /// A resolver for what a converted extension names: Carbon's assemblies, its packages
        /// and libraries, the extensions, Ferrite's bin and .NET; last, Oxide's assemblies in
        /// data/FerritePort/oxide, read and never loaded: the attributes still name
        /// Oxide.References, and reading an enum argument needs its definition.
        /// </summary>
        /// <returns>The resolver; the caller disposes it.</returns>
        internal static DefaultAssemblyResolver NewResolver()
        {
            var resolver = new DefaultAssemblyResolver();
            foreach (var directory in resolver.GetSearchDirectories())
            {
                resolver.RemoveSearchDirectory(directory);
            }

            foreach (var folder in new[]
            {
                Carbon.Core.Defines.GetManagedFolder(), Carbon.Core.Defines.GetLibFolder(),
                Carbon.Core.Defines.GetPackagesFolder(), Carbon.Core.Defines.GetManagedModulesFolder(),
                ServerPaths.UserExtensions, ServerPaths.FerriteBin, ServerPaths.RuntimeDir, ServerPaths.OxideDir
            })
            {
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    resolver.AddSearchDirectory(folder);
                }
            }

            return resolver;
        }

        /// <summary>
        /// Points the types that attributes name as text in Oxide.References, in a Newtonsoft
        /// namespace, at Newtonsoft.Json.
        /// </summary>
        /// <param name="module">The converted extension.</param>
        /// <returns>How many type names were changed.</returns>
        private static int FixAttributeTypes(ModuleDefinition module)
        {
            AssemblyNameReference newtonsoft = null;
            var changed = 0;
            foreach (var attribute in AllAttributes(module))
            {
                var arguments = attribute.ConstructorArguments
                    .Concat(attribute.Properties.Select(p => p.Argument))
                    .Concat(attribute.Fields.Select(f => f.Argument));
                foreach (var argument in arguments)
                {
                    changed += FixArgument(module, argument, ref newtonsoft);
                }
            }

            return changed;
        }

        /// <summary>Fixes the type of one attribute argument, and of the values inside it.</summary>
        /// <param name="module">The converted extension.</param>
        /// <param name="argument">The argument.</param>
        /// <param name="newtonsoft">The reference to Newtonsoft.Json, made on first use.</param>
        /// <returns>How many type names were changed.</returns>
        private static int FixArgument(ModuleDefinition module, CustomAttributeArgument argument, ref AssemblyNameReference newtonsoft)
        {
            var changed = FixType(module, argument.Type, ref newtonsoft);
            if (argument.Value is TypeReference typeValue)
            {
                changed += FixType(module, typeValue, ref newtonsoft);
            }
            else if (argument.Value is CustomAttributeArgument boxed)
            {
                changed += FixArgument(module, boxed, ref newtonsoft);
            }
            else if (argument.Value is CustomAttributeArgument[] items)
            {
                foreach (var item in items)
                {
                    changed += FixArgument(module, item, ref newtonsoft);
                }
            }

            return changed;
        }

        /// <summary>Points one type at Newtonsoft.Json when it is a Newtonsoft type of Oxide.References.</summary>
        /// <param name="module">The converted extension.</param>
        /// <param name="type">The type, or null.</param>
        /// <param name="newtonsoft">The reference to Newtonsoft.Json, made on first use.</param>
        /// <returns>1 when it was changed, 0 otherwise.</returns>
        private static int FixType(ModuleDefinition module, TypeReference type, ref AssemblyNameReference newtonsoft)
        {
            while (type is TypeSpecification specification)
            {
                type = specification.ElementType;
            }

            var outer = type;
            while (outer != null && outer.DeclaringType != null)
            {
                outer = outer.DeclaringType;
            }

            var scope = outer != null ? outer.Scope as AssemblyNameReference : null;
            if (scope == null || !string.Equals(scope.Name, OxideReferences, StringComparison.OrdinalIgnoreCase)
                || !outer.Namespace.StartsWith("Newtonsoft.Json", StringComparison.Ordinal))
            {
                return 0;
            }

            outer.Scope = newtonsoft ?? (newtonsoft = NewtonsoftReference(module));
            return 1;
        }

        /// <summary>The extension's reference to Newtonsoft.Json, added when it has none.</summary>
        /// <param name="module">The converted extension.</param>
        /// <returns>The reference, with the version the server loads.</returns>
        private static AssemblyNameReference NewtonsoftReference(ModuleDefinition module)
        {
            var existing = module.AssemblyReferences.FirstOrDefault(r => r.Name == "Newtonsoft.Json");
            if (existing != null)
            {
                return existing;
            }

            var loaded = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetName())
                .FirstOrDefault(n => n.Name == "Newtonsoft.Json");
            var reference = new AssemblyNameReference("Newtonsoft.Json", loaded != null ? loaded.Version : new Version(13, 0, 0, 0));
            if (loaded != null && loaded.GetPublicKeyToken() != null)
            {
                reference.PublicKeyToken = loaded.GetPublicKeyToken();
            }

            module.AssemblyReferences.Add(reference);
            return reference;
        }

        /// <summary>Every custom attribute of the module, of its types and of their members.</summary>
        /// <param name="module">The converted extension.</param>
        /// <returns>The attributes, each once.</returns>
        private static IEnumerable<CustomAttribute> AllAttributes(ModuleDefinition module)
        {
            var providers = new List<ICustomAttributeProvider> { module.Assembly, module };
            foreach (var type in AllTypes(module))
            {
                providers.Add(type);
                providers.AddRange(type.GenericParameters);
                providers.AddRange(type.Fields);
                providers.AddRange(type.Properties);
                providers.AddRange(type.Events);
                foreach (var method in type.Methods)
                {
                    providers.Add(method);
                    providers.Add(method.MethodReturnType);
                    providers.AddRange(method.Parameters);
                    providers.AddRange(method.GenericParameters);
                }
            }

            return providers.Where(p => p != null && p.HasCustomAttributes).SelectMany(p => p.CustomAttributes);
        }

        /// <summary>Every type of the module, nested ones included.</summary>
        /// <param name="module">The converted extension.</param>
        /// <returns>The types.</returns>
        private static IEnumerable<TypeDefinition> AllTypes(ModuleDefinition module)
        {
            var stack = new Stack<TypeDefinition>(module.Types);
            while (stack.Count > 0)
            {
                var type = stack.Pop();
                yield return type;
                foreach (var nested in type.NestedTypes)
                {
                    stack.Push(nested);
                }
            }
        }

        /// <summary>Clears the namespace of the type references nested in another type.</summary>
        /// <param name="module">The converted extension.</param>
        /// <returns>How many references were changed.</returns>
        private static int FixNestedNamespaces(ModuleDefinition module)
        {
            var changed = 0;
            foreach (var type in module.GetTypeReferences())
            {
                if (type.DeclaringType != null && !string.IsNullOrEmpty(type.Namespace))
                {
                    type.Namespace = string.Empty;
                    changed++;
                }
            }

            return changed;
        }

        /// <summary>
        /// Moves the field references whose class only inherits the field to the class that
        /// declares it, with the field's type as declared there.
        /// </summary>
        /// <param name="module">The converted extension.</param>
        /// <returns>How many references were moved.</returns>
        private static int FixInheritedFields(ModuleDefinition module)
        {
            var changed = 0;
            foreach (var field in module.GetMemberReferences().OfType<FieldReference>().ToArray())
            {
                // Generic classes are left alone: their fields are not looked up this way.
                if (field.DeclaringType is GenericInstanceType)
                {
                    continue;
                }

                TypeDefinition owner;
                try
                {
                    owner = field.DeclaringType.Resolve();
                }
                catch (AssemblyResolutionException)
                {
                    continue;
                }

                if (owner == null || owner.Fields.Any(f => f.Name == field.Name))
                {
                    continue;
                }

                var declared = DeclaredInBase(owner, field.Name);
                if (declared == null || declared.DeclaringType.HasGenericParameters)
                {
                    continue;
                }

                field.DeclaringType = module.ImportReference(declared.DeclaringType);
                field.FieldType = module.ImportReference(declared.FieldType);
                changed++;
            }

            return changed;
        }

        /// <summary>The field of that name in the closest base class that declares it.</summary>
        /// <param name="type">The class the reference names.</param>
        /// <param name="name">The field's name.</param>
        /// <returns>The field, or null when no base class declares it or one cannot be read.</returns>
        private static FieldDefinition DeclaredInBase(TypeDefinition type, string name)
        {
            var current = type;
            while (current.BaseType != null)
            {
                try
                {
                    current = current.BaseType.Resolve();
                }
                catch (AssemblyResolutionException)
                {
                    return null;
                }

                if (current == null)
                {
                    return null;
                }

                var field = current.Fields.FirstOrDefault(f => f.Name == name);
                if (field != null)
                {
                    return field;
                }
            }

            return null;
        }
    }
}
