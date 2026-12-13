using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using Ferrite.Mods;
using Oxide.Core.Extensions;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The extensions exactly as they were loaded, kept in oxide/data/FerritePort/loaded, for
    /// Oxide's compiler.
    /// </summary>
    /// <remarks>
    /// Oxide compiles plugins against the extension files on disk, not against what it loaded:
    /// Compilation.ResolveReferencePath returns the file in oxide/extensions. After a fix the two
    /// differ. The original still references UnityEngine.UI, TextRenderingModule and the other
    /// Unity assemblies, so a plugin that uses an extension's types fails to compile ("The type
    /// 'Image.Type' is defined in an assembly that is not referenced"), and an extension rescued
    /// under a temporary name (ExtensionRescue) is not found at all. A postfix on
    /// ResolveReferencePath returns the copy kept here instead, so the compiler and the plugin
    /// fixer see the same assembly the server runs. The copy is kept in memory too, and written
    /// again when deleted.
    /// </remarks>
    internal static class LoadedCopies
    {
        /// <summary>One extension as it was loaded: where its copy is kept, and its bytes.</summary>
        private sealed class Copy
        {
            /// <summary>The copy's file in oxide/data/FerritePort/loaded, named after the assembly.</summary>
            public string Path;

            /// <summary>The bytes Oxide loaded, kept to write the file again when deleted.</summary>
            public byte[] Data;
        }

        /// <summary>Assembly name, the original and the temporary one -> the copy.</summary>
        private static readonly ConcurrentDictionary<string, Copy> Copies =
            new ConcurrentDictionary<string, Copy>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Keeps what Oxide is about to load for an extension, when it differs from the file:
        /// fileName is the file, data what the fixes and Ferrite's fixer returned.
        /// </summary>
        /// <param name="fileName">The extension's file, as Oxide loads it.</param>
        /// <param name="original">The file's bytes before any fix, or null when unknown.</param>
        /// <param name="data">
        /// The bytes Oxide is about to load. When null or equal to <paramref name="original"/>, any copy
        /// kept for the extension is forgotten and deleted.
        /// </param>
        public static void Store(string fileName, byte[] original, byte[] data)
        {
            var name = Path.GetFileNameWithoutExtension(fileName);
            if (data == null || ReferenceEquals(data, original) || (original != null && data.AsSpan().SequenceEqual(original)))
            {
                Forget(name);
                return;
            }

            var assemblyName = ExtensionRescue.RenamedTo(name) ?? name;
            var copy = new Copy { Path = Path.Combine(ServerPaths.LoadedDir, assemblyName + ".dll"), Data = data };
            Write(copy);
            Copies[name] = copy;
            Copies[assemblyName] = copy;
        }

        /// <summary>
        /// The extensions Oxide loaded before this one went through Ferrite's fixer alone. Its
        /// result is the same for the same bytes, so it is computed again for them here.
        /// </summary>
        /// <param name="manager">
        /// Oxide's extension manager: of its extensions, only those loaded from oxide/extensions are
        /// looked at, and not the ones FerritePort leaves alone.
        /// </param>
        public static void StoreEarlier(ExtensionManager manager)
        {
            var userExtensions = Path.GetFullPath(ServerPaths.UserExtensions);
            foreach (var extension in manager.GetAllExtensions().ToList())
            {
                var file = extension.Filename;
                try
                {
                    if (file == null || extension.IsCoreExtension || extension.IsGameExtension
                        || AssemblyFixes.IsLeftAlone(file)
                        || !string.Equals(Path.GetDirectoryName(Path.GetFullPath(file)), userExtensions, StringComparison.OrdinalIgnoreCase)
                        || !File.Exists(file))
                    {
                        continue;
                    }

                    var original = File.ReadAllBytes(file);
                    var options = new AssemblyFixOptions();
                    options.References.Add(ServerPaths.UserExtensions);
                    var result = ModFix.FixAssembly(original, options);
                    if (!result.Refused && result.Changed)
                    {
                        Store(file, original, result.Assembly);
                    }
                }
                catch (Exception exception)
                {
                    PortLog.Warning("Could not prepare " + Path.GetFileName(file) + " for the compiler ("
                        + exception.Message + "): plugins compile against the original file");
                }
            }
        }

        /// <summary>
        /// Called once all extensions are loaded, before any plugin compiles: removes the copies
        /// this start did not make, such as those under a temporary name from a first start, or
        /// of an extension since removed. The folder then changes only when an extension does,
        /// which keeps the plugin fixes in the cache (PluginFixes keys them on its stamp).
        /// </summary>
        public static void RemoveStale()
        {
            if (!Directory.Exists(ServerPaths.LoadedDir))
            {
                return;
            }

            var kept = new System.Collections.Generic.HashSet<string>(
                Copies.Values.Select(c => Path.GetFullPath(c.Path)), StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.GetFiles(ServerPaths.LoadedDir))
            {
                if (!kept.Contains(Path.GetFullPath(file)))
                {
                    TryDelete(file);
                }
            }
        }

        /// <summary>The copy to compile against for a reference, or null to keep Oxide's.</summary>
        /// <param name="fileName">The reference's file, as Compilation.ResolveReferencePath found it.</param>
        /// <returns>
        /// The path of the copy, written again first if it was deleted; null when the extension has no
        /// copy or it cannot be written.
        /// </returns>
        public static string Resolve(string fileName)
        {
            Copy copy;
            if (fileName == null || !Copies.TryGetValue(Path.GetFileNameWithoutExtension(fileName), out copy))
            {
                return null;
            }

            if (!File.Exists(copy.Path))
            {
                Write(copy);
            }

            return File.Exists(copy.Path) ? copy.Path : null;
        }

        /// <summary>
        /// Drops an extension's copy from memory and deletes its files, under the original name and
        /// under the temporary one: the extension now loads as it is on disk.
        /// </summary>
        /// <param name="name">The extension's file name without .dll.</param>
        private static void Forget(string name)
        {
            Copy copy;
            if (Copies.TryRemove(name, out copy))
            {
                Copies.TryRemove(Path.GetFileNameWithoutExtension(copy.Path), out copy);
            }

            TryDelete(Path.Combine(ServerPaths.LoadedDir, name + ".dll"));
            TryDelete(Path.Combine(ServerPaths.LoadedDir, ExtensionRescue.Prefix + name + ".dll"));
        }

        /// <summary>Written only when it changed: Oxide caches references by their write time.</summary>
        /// <param name="copy">The copy to write, through a temporary file, to its path.</param>
        private static void Write(Copy copy)
        {
            try
            {
                if (File.Exists(copy.Path) && File.ReadAllBytes(copy.Path).AsSpan().SequenceEqual(copy.Data))
                {
                    return;
                }

                Directory.CreateDirectory(ServerPaths.LoadedDir);
                var temp = copy.Path + ".new";
                File.WriteAllBytes(temp, copy.Data);
                File.Move(temp, copy.Path, true);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                PortLog.Warning("Could not write " + ServerPaths.Hint(copy.Path) + " (" + exception.Message
                    + "): plugins compile against the original file");
            }
        }

        /// <summary>Deletes a file if it exists; a file that cannot be deleted stays.</summary>
        /// <param name="path">The file to delete.</param>
        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // A stale copy is never used: only the ones stored in this run are.
            }
        }
    }
}
