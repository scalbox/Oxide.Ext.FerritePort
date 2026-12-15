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
    /// The framework reads a plugin's '// Reference:' lines while it prepares the compilation,
    /// before any source fixer runs: ModFix and the plugin fixes only see the source when it is
    /// compiled. When a line names an assembly that does not exist, such as Unity.Mathematics or
    /// Unity.Burst, Oxide drops the plugin right there ("Assembly referenced by ... plugin does
    /// not exist") and Carbon compiles it without the reference ("Couldn't find reference"), so
    /// no fixer can help. Yet Ferrite has the counterparts (Ferrite.Mathematics; Ferrite.Jobs,
    /// which holds Ferrite.Burst), and ModFix turns 'using Unity.X;' into 'using Ferrite.X;'. So
    /// the name is replaced with the Ferrite assembly before the framework looks for it, by the
    /// rule of the plugin converter (FerritePluginFixer.FerriteReferenceFor): a prefix on
    /// Compilation.AddReference(plugin, name) on Oxide, on ScriptCompilationThread.Start on
    /// Carbon. The plugin then goes on to the fixers like any other. The file is not touched.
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
        /// The Ferrite assembly that replaces the name of a '// Reference:' line, when the name is
        /// a Unity assembly Ferrite lacks. Says in the log what was replaced, or that nothing can
        /// replace it. Never throws.
        /// </summary>
        /// <param name="plugin">The plugin's file name, such as MyPlugin.cs, or null when unknown.</param>
        /// <param name="name">The assembly name of the line, without .dll.</param>
        /// <returns>
        /// The Ferrite assembly's name; null when the name is left as it is: it exists, it is not
        /// a Unity assembly, the plugin is left alone, or nothing replaces it.
        /// </returns>
        public static string Replacement(string plugin, string name)
        {
            try
            {
                if (name == null || !FerritePluginFixer.IsMissingUnityAssembly(name, AssemblyExists))
                {
                    return null;
                }

                if (plugin != null && PortConfig.Current.IsIgnored(StatusBoard.Plugins, plugin))
                {
                    return null;
                }

                // Oxide drops a plugin whose reference is missing; Carbon compiles it without it.
#if CARBON
                const string Outcome = "Carbon compiles the plugin without it";
                const string Avoided = "Carbon would compile the plugin without it";
#else
                const string Outcome = "Oxide does not compile the plugin";
                const string Avoided = "Oxide would not compile the plugin";
#endif
                var replacement = FerritePluginFixer.FerriteReferenceFor(name, AssemblyExists, NamespaceHolders);
                if (replacement == null)
                {
                    PortLog.Warning((plugin ?? "a plugin") + ": '// Reference: " + name + "' names an assembly Ferrite lacks,"
                        + " and no Ferrite assembly replaces it: " + Outcome);
                    return null;
                }

                PortLog.Info((plugin ?? "a plugin") + ": '// Reference: " + name + "' -> " + replacement
                    + " (" + name + ".dll does not exist on Ferrite, " + Avoided + ")");
                return replacement;
            }
            catch (Exception exception)
            {
                // The framework goes on with the name as it was.
                PortLog.Error("Could not check the reference " + name, exception);
                return null;
            }
        }

        /// <summary>
        /// Whether the server has an assembly of that name, where the framework looks for one:
        /// Ferrite's bin, oxide/extensions or carbon/extensions, the runtime's folder, and Oxide's
        /// folder on Oxide, carbon/managed/lib on Carbon.
        /// </summary>
        /// <param name="name">The assembly name, without .dll.</param>
        /// <returns>True when name.dll is in one of those folders.</returns>
        private static bool AssemblyExists(string name)
        {
            var file = name + ".dll";
#if CARBON
            var framework = Carbon.Core.Defines.GetLibFolder();
#else
            var framework = ServerPaths.OxideDir;
#endif
            return new[] { ServerPaths.FerriteBin, framework, ServerPaths.UserExtensions, ServerPaths.RuntimeDir }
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
    }
}
