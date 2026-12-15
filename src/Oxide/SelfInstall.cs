using System;
using System.IO;
using Oxide.Core.Logging;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Moves this extension into Oxide's own folder, the one of Oxide.Core.dll (oxide/.oxide on
    /// the Pterodactyl egg), so that from the next start it loads before every other extension.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Oxide has no load order for extensions. It loads its own first, then those of the game,
    /// then the others: first the ones it finds in its own folder, then those of oxide/extensions,
    /// in the order the file system lists them. That order is alphabetical on Windows, but not on
    /// Linux, where it depends on the file names and stays the same at every start. An extension
    /// listed before this one goes through Ferrite's fixer alone, and an obfuscated one fails to
    /// load; ExtensionRescue loads it again under another name, but only this one move makes the
    /// next starts clean.
    /// </para>
    /// <para>
    /// The user puts the DLL in oxide/extensions, as any other extension. At its first start
    /// there it copies itself into Oxide's folder and removes the copy from oxide/extensions:
    /// when both exist, Oxide loads the one in oxide/extensions, the late one. A new version put
    /// in oxide/extensions does the same, replacing the copy in Oxide's folder. Oxide's updates
    /// extract their files over that folder and leave the others alone; if one ever removes it,
    /// putting the DLL in oxide/extensions again starts over.
    /// </para>
    /// <para>
    /// Oxide warns at every start that an extension in its folder should be moved to
    /// oxide/extensions. For this one that advice is wrong, so a prefix on the root logger drops
    /// that warning while the extensions load, and is removed once they are loaded.
    /// </para>
    /// </remarks>
    internal static class SelfInstall
    {
        /// <summary>
        /// The start of Oxide's warning that this extension was loaded from its folder and should be
        /// moved to oxide/extensions.
        /// </summary>
        private static readonly string WarningStart =
            "Extension '" + Path.GetFileNameWithoutExtension(ServerPaths.OwnFileName) + "' was loaded from ";

        /// <summary>The copy in Oxide's folder, where it belongs.</summary>
        public static string InstalledFile
        {
            get { return Path.Combine(ServerPaths.OxideDir, ServerPaths.OwnFileName); }
        }

        /// <summary>
        /// Called once loaded, with the file Oxide loaded it from. Nothing to do when that is
        /// already Oxide's folder; a failure leaves everything as it is, and the extensions
        /// listed before this one keep being rescued at each start.
        /// </summary>
        /// <param name="loadedFrom">
        /// The file Oxide loaded this extension from. Moved only from oxide/extensions; from any other
        /// folder a warning says where to put it.
        /// </param>
        public static void Run(string loadedFrom)
        {
            var from = Path.GetFullPath(loadedFrom);
            var installed = Path.GetFullPath(InstalledFile);
            if (SamePath(from, installed))
            {
                return;
            }

            if (!SamePath(Path.GetDirectoryName(from), Path.GetFullPath(ServerPaths.UserExtensions)))
            {
                PortLog.Warning("Loaded from " + ServerPaths.Hint(from) + ": put " + ServerPaths.OwnFileName
                    + " in oxide/extensions, and it moves itself into " + ServerPaths.Hint(ServerPaths.OxideDir));
                return;
            }

            try
            {
                var replaced = File.Exists(installed);
                var temp = installed + ".new";
                File.WriteAllBytes(temp, File.ReadAllBytes(from));
                File.Move(temp, installed, true);

                // Oxide read the whole file before loading it: nothing holds it open.
                File.Delete(from);
                PortLog.Info((replaced ? "Updated " : "Installed ") + ServerPaths.Hint(installed)
                    + " and removed it from oxide/extensions: from the next start it loads before every other extension");
            }
            catch (Exception exception)
            {
                PortLog.Warning("Could not move " + ServerPaths.OwnFileName + " into " + ServerPaths.Hint(ServerPaths.OxideDir)
                    + " (" + exception.Message + "): it keeps loading from oxide/extensions, and the extensions that"
                    + " fail before it are loaded again, fixed, at every start");
            }
        }

        /// <summary>
        /// Harmony prefix on CompoundLogger.Write(LogType, string, object[]): false drops the
        /// message. Only Oxide's advice to move this extension into oxide/extensions is dropped.
        /// </summary>
        /// <param name="__0">Harmony passes the first argument of Write: the message's level.</param>
        /// <param name="__1">
        /// Harmony passes the second argument of Write: the message's format string, before its
        /// arguments are put in. Read only, never changed.
        /// </param>
        /// <returns>
        /// False to skip Write and drop the message, when it is a warning that starts like Oxide's
        /// advice about this extension; true, also on any failure, to let Write go on.
        /// </returns>
        public static bool BeforeLogWrite(LogType __0, string __1)
        {
            try
            {
                return !(__0 == LogType.Warning && __1 != null && __1.StartsWith(WarningStart, StringComparison.Ordinal));
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>
        /// Whether two full paths name the same file or folder: case ignored on Windows only, and a
        /// trailing separator ignored.
        /// </summary>
        /// <param name="a">The first full path.</param>
        /// <param name="b">The second full path.</param>
        /// <returns>True when they are the same path.</returns>
        private static bool SamePath(string a, string b)
        {
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(a.TrimEnd(Path.DirectorySeparatorChar), b.TrimEnd(Path.DirectorySeparatorChar), comparison);
        }
    }
}
