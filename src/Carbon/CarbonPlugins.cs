using System;
using System.IO;
using System.Linq;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// What the plugin fixer gets on Carbon. Carbon calls its source fixer with the source only,
    /// so the references are put together here, as the converter does: the plugin is compiled
    /// first as Oxide would compile it (.NET, Ferrite's bin, Oxide's assemblies from
    /// data/FerritePort/oxide, the extensions as fixed), then as Carbon does (CarbonCheck).
    /// </summary>
    internal static class CarbonPlugins
    {
        /// <summary>
        /// Oxide's defines on a Ferrite server, for the compilation as Oxide: OXIDE, OXIDEMOD and
        /// OXIDE_PUBLICIZED from Oxide.CSharp, RUST from Oxide.Rust, FERRITE from Oxide.Ferrite.
        /// The fixer adds the .NET ones. Carbon's own (CARBON, ...) are those of the Carbon check.
        /// </summary>
        public static readonly string[] OxideDefines = { "OXIDE", "OXIDEMOD", "OXIDE_PUBLICIZED", "RUST", "FERRITE" };

        /// <summary>
        /// Part of the key of every plugin's cache entry on Carbon: changed whenever the way the
        /// references are put together changes, so that the plugins are checked again with them.
        /// </summary>
        public const string Recipe = "carbon-references-3";

        /// <summary>
        /// The user's extensions as the fixer references them: the fixed copy of each one when
        /// FerritePort changed it, the file itself otherwise. Not this extension.
        /// </summary>
        /// <returns>The paths, one per extension; empty when the folder cannot be read.</returns>
        public static string[] ExtensionPaths()
        {
            try
            {
                return Directory.GetFiles(ServerPaths.UserExtensions, ServerPaths.ExtensionPattern)
                    .Where(f => !AssemblyFixes.IsOwnFile(f))
                    .Select(AssemblyFixes.PassedOn)
                    .ToArray();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return new string[0];
            }
        }

        /// <summary>
        /// The DLLs of bin a plugin is not compiled against, as Oxide and Carbon leave them out:
        /// the Steamworks build of the other system (both define the same types, CS0433), and
        /// Ferrite's analyzers, code fixes and tests.
        /// </summary>
        /// <param name="name">The DLL's name, without .dll.</param>
        /// <returns>True when the DLL is left out.</returns>
        private static bool IsExcluded(string name)
        {
            var otherSteamworks = OperatingSystem.IsWindows() ? "Facepunch.Steamworks.Posix" : "Facepunch.Steamworks.Win64";
            return name.Equals(otherSteamworks, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("ferrite-", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Ferrite.Mods.Analyzers", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Ferrite.Mods.CodeFixes", StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The references of the compilation as Oxide: .NET, Ferrite's bin, Oxide's assemblies
        /// and the extensions. Null when Oxide's assemblies are not there yet: nothing is fixed.
        /// </summary>
        /// <returns>The paths of the references, or null.</returns>
        public static string[] References()
        {
            if (!OxidePackage.Present)
            {
                return null;
            }

            // bin as Oxide leaves it: its package replaces some of Steam's DLLs.
            var replaced = Directory.Exists(OxidePackage.BinDir)
                ? Directory.GetFiles(OxidePackage.BinDir, "*.dll")
                : new string[0];
            var names = new System.Collections.Generic.HashSet<string>(replaced.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
            return Directory.GetFiles(ServerPaths.FerriteBin, "*.dll")
                .Where(f => !names.Contains(Path.GetFileName(f)) && !IsExcluded(Path.GetFileNameWithoutExtension(f)))
                .Concat(replaced)
                .Concat(Directory.GetFiles(ServerPaths.OxideDir, "*.dll"))
                .Concat(ExtensionPaths())
                .Concat(Directory.GetFiles(ServerPaths.RuntimeDir, "*.dll"))
                .ToArray();
        }
    }
}
