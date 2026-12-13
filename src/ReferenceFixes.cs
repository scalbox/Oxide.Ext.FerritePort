using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using RustFerritePort;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The '// Reference: Unity.X' lines of plugins, for a Unity assembly Ferrite lacks.
    /// </summary>
    /// <remarks>
    /// Oxide reads a plugin's '// Reference:' lines while it prepares the compilation
    /// (Compilation.PreparseScript), before any source fixer runs: ModFix and the plugin fixes
    /// only see the source when it is compiled. When a line names an assembly that does not exist,
    /// such as Unity.Mathematics or Unity.Burst, Oxide drops the plugin right there ("Assembly
    /// referenced by ... plugin does not exist"), and no fixer ever sees it. Yet Ferrite has the
    /// counterparts (Ferrite.Mathematics; Ferrite.Jobs, which holds Ferrite.Burst), and ModFix
    /// turns 'using Unity.X;' into 'using Ferrite.X;'. So a prefix on
    /// Compilation.AddReference(plugin, name) replaces the name with the Ferrite assembly, by the
    /// rule of the plugin converter (FerritePluginFixer.FerriteReferenceFor), and the plugin goes
    /// on to the fixers like any other. The file is not touched.
    /// </remarks>
    internal static class ReferenceFixes
    {
        /// <summary>Taken while the namespaces are read, so that they are read once.</summary>
        private static readonly object Gate = new object();

        /// <summary>
        /// Namespace -> the Ferrite bin assemblies with public types in it, read once when needed.
        /// </summary>
        private static Dictionary<string, List<string>> _namespaces;

        /// <summary>
        /// Harmony prefix on Compilation.AddReference(CompilablePlugin, string): __0 is the plugin,
        /// __1 the assembly name of its '// Reference:' line, replaced when Ferrite lacks it.
        /// </summary>
        /// <param name="__0">
        /// Harmony passes the first argument of AddReference: the CompilablePlugin whose line is read,
        /// taken as object because the type is Oxide's. Only its Name is read, for the log.
        /// </param>
        /// <param name="__1">
        /// Harmony passes the second argument by reference: the assembly name of the '// Reference:'
        /// line. Rewritten to the Ferrite assembly when the name is a Unity assembly Ferrite lacks and
        /// one replaces it; AddReference then goes on with the new name. Left as it is otherwise.
        /// </param>
        public static void BeforeAddReference(object __0, ref string __1)
        {
            try
            {
                var name = __1;
                if (name == null || !FerritePluginFixer.IsMissingUnityAssembly(name, AssemblyExists))
                {
                    return;
                }

                var plugin = PluginName(__0);
                if (plugin != null && PortConfig.Current.IsIgnored(StatusBoard.Plugins, plugin))
                {
                    return;
                }

                var replacement = FerritePluginFixer.FerriteReferenceFor(name, AssemblyExists, NamespaceHolders);
                if (replacement == null)
                {
                    PortLog.Warning((plugin ?? "a plugin") + ": '// Reference: " + name + "' names an assembly Ferrite lacks,"
                        + " and no Ferrite assembly replaces it: Oxide does not compile the plugin");
                    return;
                }

                __1 = replacement;
                PortLog.Info((plugin ?? "a plugin") + ": '// Reference: " + name + "' -> " + replacement
                    + " (" + name + ".dll does not exist on Ferrite, Oxide would not compile the plugin)");
            }
            catch (Exception exception)
            {
                // Oxide goes on with the name as it was.
                PortLog.Error("Could not check the reference " + __1, exception);
            }
        }

        /// <summary>Whether the server has an assembly of that name, where Oxide looks for one.</summary>
        /// <param name="name">The assembly name, without .dll.</param>
        /// <returns>
        /// True when name.dll is in Ferrite's bin, Oxide's folder, oxide/extensions or the runtime's
        /// folder.
        /// </returns>
        private static bool AssemblyExists(string name)
        {
            var file = name + ".dll";
            return new[] { ServerPaths.FerriteBin, ServerPaths.OxideDir, ServerPaths.UserExtensions, ServerPaths.RuntimeDir }
                .Any(folder => !string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, file)));
        }

        /// <summary>The Ferrite bin assemblies with public types in the namespace fullName.</summary>
        /// <param name="fullName">The full namespace, such as Ferrite.Mathematics.</param>
        /// <returns>The names of those assemblies; an empty list when none has the namespace.</returns>
        private static IList<string> NamespaceHolders(string fullName)
        {
            lock (Gate)
            {
                if (_namespaces == null)
                {
                    _namespaces = ReadNamespaces(ServerPaths.FerriteBin);
                }

                List<string> holders;
                return _namespaces.TryGetValue(fullName, out holders) ? holders : new List<string>();
            }
        }

        /// <summary>
        /// Reads the metadata of every DLL in a folder, without loading it, and lists the namespaces
        /// of its public types. Native DLLs are skipped.
        /// </summary>
        /// <param name="folder">The folder to read, Ferrite's bin.</param>
        /// <returns>Namespace -> the names of the assemblies with public types in it.</returns>
        private static Dictionary<string, List<string>> ReadNamespaces(string folder)
        {
            var namespaces = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var file in Directory.GetFiles(folder, "*.dll"))
            {
                try
                {
                    using (var stream = File.OpenRead(file))
                    using (var pe = new PEReader(stream))
                    {
                        if (!pe.HasMetadata)
                        {
                            continue;
                        }

                        var reader = pe.GetMetadataReader();
                        if (!reader.IsAssembly)
                        {
                            continue;
                        }

                        var assembly = reader.GetString(reader.GetAssemblyDefinition().Name);
                        foreach (var handle in reader.TypeDefinitions)
                        {
                            var type = reader.GetTypeDefinition(handle);
                            if ((type.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public)
                            {
                                continue;
                            }

                            var space = reader.GetString(type.Namespace);
                            List<string> holders;
                            if (!namespaces.TryGetValue(space, out holders))
                            {
                                namespaces[space] = holders = new List<string>();
                            }

                            if (!holders.Contains(assembly))
                            {
                                holders.Add(assembly);
                            }
                        }
                    }
                }
                catch (BadImageFormatException)
                {
                    // A native DLL: no types.
                }
            }

            return namespaces;
        }

        /// <summary>The plugin's file name, from CompilableFile.Name, or null.</summary>
        /// <param name="plugin">The CompilablePlugin Harmony passed, or null.</param>
        /// <returns>The plugin's name with .cs, such as MyPlugin.cs; null when it cannot be read.</returns>
        private static string PluginName(object plugin)
        {
            var field = plugin == null ? null : plugin.GetType().GetField("Name", BindingFlags.Public | BindingFlags.Instance);
            var name = field != null ? field.GetValue(plugin) as string : null;
            return name == null ? null : name + ".cs";
        }
    }
}
