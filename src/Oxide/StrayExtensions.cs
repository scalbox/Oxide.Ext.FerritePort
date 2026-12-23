using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Oxide.Core;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Moves into oxide/extensions the extensions written into Oxide's own folder (oxide/.oxide on
    /// the Pterodactyl egg), where they would load twice.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Some extensions update themselves while the server runs: they download their new version
    /// and write it into Interface.Oxide.ExtensionDirectory. On Unity that was the folder where
    /// the extensions were; on Oxide for Ferrite it is Oxide's own folder, while the extension
    /// still sits in oxide/extensions. At the next start Oxide finds two copies with the same
    /// assembly name: it loads the one in its folder first, and .NET refuses the other ("A
    /// different copy of assembly ... is already loaded"), so the extension and the plugins that
    /// need it are lost. On Carbon the same folder is carbon/extensions, and nothing goes wrong.
    /// </para>
    /// <para>
    /// So every Oxide.Ext.*.dll found in Oxide's folder, other than this extension, is moved over
    /// the copy in oxide/extensions: when this extension loads, every 30 seconds while the server
    /// runs, and when Oxide is about to load one from there. Oxide is then told to skip that
    /// file, and loads the moved copy from oxide/extensions, with the fixes. An extension that
    /// Oxide loaded from its folder before this one stays loaded until the next start, and so
    /// does the old version of one updated while the server runs: then a warning in the console
    /// asks for a restart.
    /// </para>
    /// </remarks>
    internal static class StrayExtensions
    {
        /// <summary>
        /// How long a file must have been left alone before the periodic check moves it: an
        /// updater may still be writing it.
        /// </summary>
        private static readonly TimeSpan Settled = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Set once Oxide has loaded all extensions (OnModLoad): from then on, a file moved
        /// over a different copy is an update that needs a restart.
        /// </summary>
        public static volatile bool ExtensionsLoaded;

        /// <summary>Guards <see cref="Moved"/> and <see cref="Warned"/>.</summary>
        private static readonly object Gate = new object();

        /// <summary>Full paths of the files moved away from Oxide's folder since the start.</summary>
        private static readonly HashSet<string> Moved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Full paths of the files that could not be moved and were already logged.</summary>
        private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Moves every extension found in Oxide's folder. Never throws: a file that cannot be
        /// moved is tried again at the next check.
        /// </summary>
        /// <param name="waitForWriter">
        /// True to leave alone the files written in the last seconds, which an updater may still
        /// be writing; false at the start, when nothing is writing them.
        /// </param>
        public static void MoveAll(bool waitForWriter)
        {
            try
            {
                if (!Directory.Exists(ServerPaths.OxideDir))
                {
                    return;
                }

                foreach (var file in Directory.GetFiles(ServerPaths.OxideDir, "Oxide.Ext.*.dll").Where(IsStray))
                {
                    if (waitForWriter && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < Settled)
                    {
                        continue;
                    }

                    Move(file);
                }
            }
            catch (Exception exception)
            {
                PortLog.Warning("Could not look for extensions in " + ServerPaths.Hint(ServerPaths.OxideDir) + " ("
                    + exception.Message + "): trying again later");
            }
        }

        /// <summary>
        /// Called before Oxide loads an extension: true when the file is one of those that belong
        /// in oxide/extensions, already moved there or moved now, so that Oxide skips it and loads
        /// the copy in oxide/extensions instead. Never throws.
        /// </summary>
        /// <param name="filename">The extension's file, as Oxide passes it to LoadExtension.</param>
        /// <returns>True to skip the load; false to let Oxide load the file as usual.</returns>
        public static bool ShouldSkip(string filename)
        {
            try
            {
                if (filename == null)
                {
                    return false;
                }

                var full = Path.GetFullPath(filename);
                lock (Gate)
                {
                    if (Moved.Contains(full))
                    {
                        return true;
                    }
                }

                return File.Exists(full) && IsStray(full) && Move(full);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Whether a file is an extension in Oxide's own folder other than this one: Oxide.Ext.*.dll
        /// directly in that folder.
        /// </summary>
        /// <param name="file">The file's path.</param>
        /// <returns>True when it belongs in oxide/extensions.</returns>
        private static bool IsStray(string file)
        {
            var name = Path.GetFileName(file);
            return name.StartsWith("Oxide.Ext.", StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(name, ServerPaths.OwnFileName, StringComparison.OrdinalIgnoreCase)
                && SameFolder(Path.GetDirectoryName(Path.GetFullPath(file)), ServerPaths.OxideDir);
        }

        /// <summary>
        /// Moves one file over its copy in oxide/extensions, through a temporary file there, and
        /// says so in the log. Never throws.
        /// </summary>
        /// <param name="file">The full path of the file in Oxide's folder.</param>
        /// <returns>True when the file is no longer in Oxide's folder and its bytes are in oxide/extensions.</returns>
        private static bool Move(string file)
        {
            var name = Path.GetFileName(file);
            var target = Path.Combine(ServerPaths.UserExtensions, name);
            try
            {
                var data = File.ReadAllBytes(file);
                var replaced = File.Exists(target);
                var same = replaced && File.ReadAllBytes(target).AsSpan().SequenceEqual(data);
                if (!same)
                {
                    Directory.CreateDirectory(ServerPaths.UserExtensions);
                    var temp = target + ".ferriteport-new";
                    File.WriteAllBytes(temp, data);
                    File.Move(temp, target, true);
                }

                File.Delete(file);
                lock (Gate)
                {
                    Moved.Add(Path.GetFullPath(file));
                }

                var what = name + " was in " + ServerPaths.Hint(ServerPaths.OxideDir)
                    + ", where an extension's own updater writes on Ferrite: "
                    + (same ? "the same file is in oxide/extensions, so it was removed"
                        : (replaced ? "moved into oxide/extensions over the copy there" : "moved into oxide/extensions"));
                string loadedFrom;
                var loadedFromOxideDir = IsLoaded(name, out loadedFrom)
                    && SameFolder(Path.GetDirectoryName(loadedFrom), ServerPaths.OxideDir);

                // Once the extensions are loaded, a different file is an update the running server
                // does not have; the lookup of the loaded extensions is not needed for that, and
                // at a first start it can miss them. Before, Oxide loads the moved file itself,
                // unless it already took the copy in its own folder, without the fixes.
                // An extension in IgnoredExtensions is moved too, because two copies would clash all
                // the same, but it gets no fix.
                var ignored = AssemblyFixes.IsLeftAlone(target);
                if ((ExtensionsLoaded && !same) || loadedFromOxideDir)
                {
                    PortLog.Warning(what + ". RESTART THE SERVER to load it" + (ignored ? string.Empty : ", fixed")
                        + ": until then the copy already loaded, if any, keeps running");
                }
                else
                {
                    PortLog.Info(what + ". Only one copy is loaded, from oxide/extensions"
                        + (ignored ? string.Empty : ", with the fixes"));
                }

                return true;
            }
            catch (Exception exception)
            {
                // Once per file, not every 30 seconds: the next check tries again anyway.
                lock (Gate)
                {
                    if (!Warned.Add(Path.GetFullPath(file)))
                    {
                        return false;
                    }
                }

                PortLog.Warning("Could not move " + name + " from " + ServerPaths.Hint(ServerPaths.OxideDir)
                    + " into oxide/extensions (" + exception.Message + "): with a copy in both folders, Oxide"
                    + " loads only the first one; move it by hand");
                return false;
            }
        }

        /// <summary>Whether Oxide has an extension loaded from a file with this name, in any folder.</summary>
        /// <param name="name">The file name, such as Oxide.Ext.MyExtension.dll.</param>
        /// <param name="loadedFrom">The full path of the file it was loaded from, or null.</param>
        /// <returns>True when such an extension is loaded.</returns>
        private static bool IsLoaded(string name, out string loadedFrom)
        {
            loadedFrom = null;
            try
            {
                // A snapshot, and null entries skipped: the list is Oxide's own, read from a timer.
                var extension = Interface.Oxide.GetAllExtensions().ToArray().FirstOrDefault(e => e != null
                    && e.Filename != null
                    && string.Equals(Path.GetFileName(e.Filename), name, StringComparison.OrdinalIgnoreCase));
                if (extension == null)
                {
                    return false;
                }

                loadedFrom = Path.GetFullPath(extension.Filename);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Whether two folders are the same: case ignored on Windows only.</summary>
        /// <param name="a">The first folder.</param>
        /// <param name="b">The second folder.</param>
        /// <returns>True when they are the same folder.</returns>
        private static bool SameFolder(string a, string b)
        {
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar), comparison);
        }
    }
}
