using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Loads again, under a temporary name, the extensions that failed to load before this one,
    /// so that they work from this start on, without a restart.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When FerritePort is not yet in Oxide's folder (its first start, see SelfInstall), the
    /// extensions listed before it in oxide/extensions are loaded without its fixes. An
    /// obfuscated one then fails in AssemblyLoadContext.LoadFromStream ("Enclosing type(s) not
    /// found"), and .NET remembers that failure for the assembly's name until the process ends:
    /// loading the fixed bytes under the same name fails the same way, and so does every later
    /// lookup of that name, from Oxide or from a compiled plugin. Oxide loads both extensions and
    /// plugins into the default load context, which can never unload anything.
    /// </para>
    /// <para>
    /// The failure belongs to the name, not to the code: the fixed copy loads under another one.
    /// So the extension is loaded again with its assembly renamed to FerritePort.Name, after
    /// Ferrite's fixer (ModFix) has seen it under its own name. The new name must not start with
    /// Oxide.Ext. or Oxide.Game.: Oxide's compiler reads a reference named Oxide.Ext.X as the
    /// extension X, and drops the plugin when no loaded extension is called X ("is referenced by
    /// ... plugin but is not loaded"). Every reference to it is renamed
    /// too, in the extensions loaded afterwards and in the copies the compiler reads
    /// (LoadedCopies), so plugins compile and bind against the renamed assembly. The file on disk
    /// is never touched, and Oxide still shows the extension under the name it declares. At the
    /// next start FerritePort loads first and nothing is renamed any more.
    /// </para>
    /// <para>
    /// Extensions that loaded before FerritePort without failing cannot be loaded again: the
    /// default load context has them already, and their code is running. They stay as Ferrite's
    /// fixer made them until the next start.
    /// </para>
    /// </remarks>
    internal static class ExtensionRescue
    {
        /// <summary>Put before the assembly name of a rescued extension.</summary>
        public const string Prefix = "FerritePort.";

        /// <summary>Guards <see cref="Renames"/> and <see cref="Files"/>.</summary>
        private static readonly object Gate = new object();

        /// <summary>Assembly name -> temporary name, for every rescued extension.</summary>
        private static readonly Dictionary<string, string> Renames = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Full path of a rescued file -> its assembly name.</summary>
        private static readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Where Cecil finds the assemblies an extension references: writing one back can need
        /// them (Oxide.References, for one). Taken from the server on first use.
        /// </summary>
        private static string[] _searchDirs;

        /// <summary>
        /// A Cecil resolver that looks in the server's bin, Oxide's folder, oxide/extensions and the
        /// .NET runtime, those of them that exist.
        /// </summary>
        /// <returns>A new resolver, which the caller disposes.</returns>
        private static DefaultAssemblyResolver CreateResolver()
        {
            if (_searchDirs == null)
            {
                _searchDirs = new[] { ServerPaths.FerriteBin, ServerPaths.OxideDir, ServerPaths.UserExtensions, ServerPaths.RuntimeDir };
            }

            var resolver = new DefaultAssemblyResolver();
            foreach (var directory in _searchDirs.Where(Directory.Exists))
            {
                resolver.AddSearchDirectory(directory);
            }

            return resolver;
        }

        /// <summary>
        /// Records the extensions to load again and returns them in the order to load them: an
        /// extension comes after the rescued ones it references, which must be loaded by the time
        /// its own code asks for them.
        /// </summary>
        /// <param name="files">
        /// The files of the extensions that failed to load. One that cannot be read is skipped, with
        /// a warning.
        /// </param>
        /// <returns>The full paths of the files to load again, in load order.</returns>
        public static IList<string> Plan(IEnumerable<string> files)
        {
            var references = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var byName = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var file in files)
            {
                try
                {
                    using (var module = ModuleDefinition.ReadModule(file, new ReaderParameters { ReadingMode = ReadingMode.Deferred }))
                    {
                        var name = module.Assembly.Name.Name;
                        byName[name] = Path.GetFullPath(file);
                        references[name] = module.AssemblyReferences.Select(r => r.Name).ToList();
                    }
                }
                catch (Exception exception)
                {
                    PortLog.Warning("Could not read " + Path.GetFileName(file) + " (" + exception.Message
                        + "): it is not loaded again until the next restart");
                }
            }

            lock (Gate)
            {
                foreach (var pair in byName)
                {
                    Renames[pair.Key] = Prefix + pair.Key;
                    Files[pair.Value] = pair.Key;
                }
            }

            var order = new List<string>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in byName.Keys.OrderBy(n => n, StringComparer.Ordinal))
            {
                Visit(name, references, visited, order);
            }

            return order.Select(n => byName[n]).ToList();
        }

        /// <summary>
        /// Depth-first walk for <see cref="Plan"/>: adds the rescued extensions an extension
        /// references to the order, then the extension itself. Each one is added once.
        /// </summary>
        /// <param name="name">The assembly name of the extension to add.</param>
        /// <param name="references">
        /// Assembly name -> the names it references, for every extension to rescue.
        /// </param>
        /// <param name="visited">The names already reached; a name in it is not walked again.</param>
        /// <param name="order">The load order built so far, which the name is appended to.</param>
        private static void Visit(string name, Dictionary<string, List<string>> references, HashSet<string> visited,
            List<string> order)
        {
            if (!visited.Add(name))
            {
                return;
            }

            foreach (var reference in references[name].Where(references.ContainsKey))
            {
                Visit(reference, references, visited, order);
            }

            order.Add(name);
        }

        /// <summary>The temporary name of a rescued assembly, or null.</summary>
        /// <param name="assemblyName">The assembly name the extension declares; null is allowed.</param>
        /// <returns>
        /// The name it is loaded under at this start, or null when it is not rescued.
        /// </returns>
        public static string RenamedTo(string assemblyName)
        {
            lock (Gate)
            {
                string renamed;
                return assemblyName != null && Renames.TryGetValue(assemblyName, out renamed) ? renamed : null;
            }
        }

        /// <summary>
        /// Called with what Ferrite's fixer returned for an extension about to be loaded: renames
        /// a rescued extension, and the references to rescued extensions in any extension.
        /// Returns the bytes as they are when there is nothing to rename.
        /// </summary>
        /// <param name="fileName">The extension's file, which tells whether it is a rescued one.</param>
        /// <param name="data">What Ferrite's fixer returned for it; null when it refused it.</param>
        /// <returns>
        /// The assembly written again with the new names, or <paramref name="data"/> itself when
        /// nothing changed (null stays null).
        /// </returns>
        public static byte[] Apply(string fileName, byte[] data)
        {
            Dictionary<string, string> renames;
            string ownName;
            lock (Gate)
            {
                if (data == null || Renames.Count == 0)
                {
                    return data;
                }

                renames = new Dictionary<string, string>(Renames, StringComparer.Ordinal);
                Files.TryGetValue(Path.GetFullPath(fileName), out ownName);
            }

            using (var resolver = CreateResolver())
            using (var module = ModuleDefinition.ReadModule(new MemoryStream(data),
                new ReaderParameters { ReadingMode = ReadingMode.Immediate, AssemblyResolver = resolver }))
            {
                var changed = false;
                if (ownName != null && module.Assembly.Name.Name == ownName)
                {
                    module.Assembly.Name.Name = renames[ownName];
                    module.Name = renames[ownName] + ".dll";
                    changed = true;
                }

                foreach (var reference in module.AssemblyReferences)
                {
                    string renamed;
                    if (renames.TryGetValue(reference.Name, out renamed))
                    {
                        reference.Name = renamed;
                        changed = true;
                    }
                }

                // IgnoresAccessChecksTo and InternalsVisibleTo name assemblies as text.
                foreach (var attribute in module.Assembly.CustomAttributes)
                {
                    var type = attribute.AttributeType.Name;
                    if ((type != "IgnoresAccessChecksToAttribute" && type != "InternalsVisibleToAttribute")
                        || attribute.ConstructorArguments.Count != 1 || !(attribute.ConstructorArguments[0].Value is string))
                    {
                        continue;
                    }

                    var value = (string)attribute.ConstructorArguments[0].Value;
                    var comma = value.IndexOf(',');
                    var target = comma < 0 ? value : value.Substring(0, comma);
                    string renamed;
                    if (renames.TryGetValue(target.Trim(), out renamed))
                    {
                        var argument = attribute.ConstructorArguments[0];
                        attribute.ConstructorArguments[0] = new CustomAttributeArgument(argument.Type,
                            renamed + (comma < 0 ? string.Empty : value.Substring(comma)));
                        changed = true;
                    }
                }

                if (!changed)
                {
                    return data;
                }

                var output = new MemoryStream();
                module.Write(output);
                return output.ToArray();
            }
        }
    }
}
