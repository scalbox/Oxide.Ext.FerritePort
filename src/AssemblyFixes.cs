using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RustFerritePort;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The extension fixes of rust-ferrite-port, applied to each extension Oxide is about to load,
    /// before Ferrite's official fixer (ModFix), as the converter does.
    /// </summary>
    internal static class AssemblyFixes
    {
        /// <summary>
        /// The stamp of the server's own assemblies (Ferrite's bin, Oxide's folder) and of the runtime
        /// folder, part of every key. They do not change while the server runs: stamped once.
        /// </summary>
        private static readonly Lazy<string> ServerStamp = new Lazy<string>(() =>
            Fingerprint.OfFolder(ServerPaths.FerriteBin, "*.dll") + "|"
            + Fingerprint.OfFolder(ServerPaths.OxideDir, "*.dll", ServerPaths.OwnFileName) + "|"
            + ServerPaths.RuntimeDir);

        /// <summary>This extension's own file: it is never fixed.</summary>
        public static string OwnFile { get; set; }

        /// <summary>Whether a file is this extension's own DLL.</summary>
        /// <param name="fileName">The path of the file, absolute or relative.</param>
        /// <returns>True when it is the same file as OwnFile.</returns>
        public static bool IsOwnFile(string fileName)
        {
            return string.Equals(Path.GetFullPath(fileName), OwnFile, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Files FerritePort does not look at: itself, and those in IgnoredExtensions.</summary>
        /// <param name="fileName">The path of the extension.</param>
        /// <returns>True when the file is passed on as it is, with no fix and no report.</returns>
        public static bool IsLeftAlone(string fileName)
        {
            return IsOwnFile(fileName) || PortConfig.Current.IsIgnored(StatusBoard.Extensions, fileName);
        }

        /// <summary>
        /// Fixes an extension for Ferrite with the engine (UnityToFerritePatcher), or takes the result
        /// from the cache when nothing changed; writes the fixed copy and its report, and says what
        /// was done in the log and the status.
        /// </summary>
        /// <param name="fileName">The path of the extension Oxide is loading.</param>
        /// <param name="data">The bytes Oxide read from it.</param>
        /// <returns>
        /// The fixed bytes, or <paramref name="data"/> when there is nothing to fix or it could not be
        /// fixed.
        /// </returns>
        public static byte[] Fix(string fileName, byte[] data)
        {
            if (data == null || IsLeftAlone(fileName))
            {
                return data;
            }

            var name = Path.GetFileName(fileName);

            // The same DLL, extension, engines and server assemblies give the same result. The
            // other extensions and the Unity assemblies count too: references resolve to them.
            var key = Fingerprint.Of(data) + "|" + Fingerprint.Versions + "|" + ServerStamp.Value + "|"
                + Fingerprint.OfFolder(ServerPaths.UserExtensions, "*.dll", ServerPaths.OwnFileName) + "|"
                + Fingerprint.OfFolder(ServerPaths.UnityManaged, "*.dll");
            CacheEntry cached;
            byte[] cachedData;
            if (FixCache.TryGet(StatusBoard.Extensions, name, key, out cached, out cachedData))
            {
                Announce(name, cached, true);
                return cachedData ?? data;
            }

            var temp = Path.Combine(ServerPaths.WorkDir, "temp");
            Directory.CreateDirectory(temp);
            var id = Guid.NewGuid().ToString("N");
            var input = Path.Combine(temp, id + "-in.dll");
            var output = Path.Combine(temp, id + "-out.dll");

            try
            {
                File.WriteAllBytes(input, data);

                // Search order: the Ferrite assemblies win over everything, the runtime comes last.
                var searchDirs = new[]
                {
                    ServerPaths.FerriteBin,
                    ServerPaths.OxideDir,
                    ServerPaths.UserExtensions,
                    ServerPaths.RuntimeDir
                };
                var report = UnityToFerritePatcher.Run(input, output, searchDirs, ServerPaths.FerriteBin,
                    ServerPaths.UnityManaged, ServerPaths.RuntimeDir, true, false);
                var entry = new CacheEntry { Key = key };
                byte[] fixedData = null;

                if (!report.Written)
                {
                    var reason = report.Errors.Concat(report.Unresolved).FirstOrDefault() ?? "nothing written";
                    if (report.UnityReferencesFound > 0 && !UnityAssemblies.Present)
                    {
                        reason = "it uses Unity types, and the Unity assemblies are not in data/FerritePort/unity yet";
                    }

                    entry.Summary = "not fixed (" + reason + "); passed on to Ferrite's fixer as it is, see "
                        + ServerPaths.ReportHint(StatusBoard.Extensions, name);
                    entry.Warn = true;
                    entry.ErrorsLeft = report.Errors.Count + report.Unresolved.Count;
                }
                else if (Changed(report))
                {
                    fixedData = File.ReadAllBytes(output);
                    entry.Fixes = report.Mapped.Count + report.Neutralized.Count + report.Stubbed.Count;
                    entry.Summary = "fixed for Ferrite, " + report.Mapped.Count + " Unity types remapped, "
                        + report.Neutralized.Count + " neutralized, " + report.Stubbed.Count
                        + " calls stubbed, see " + ServerPaths.ReportHint(StatusBoard.Extensions, name);
                    // Stubbed calls are features that no longer do anything on Ferrite.
                    entry.Warn = report.Stubbed.Count > 0;
                }

                FixCache.Store(StatusBoard.Extensions, name, entry, fixedData, Report(report).ToArray());
                Announce(name, entry, false);
                return fixedData ?? data;
            }
            finally
            {
                TryDelete(input);
                TryDelete(output);
            }
        }

        /// <summary>
        /// Says what was done to an extension: in the status, and in the log when there is a summary;
        /// from the cache, also how it failed the last time it was loaded like this.
        /// </summary>
        /// <param name="name">The file name of the extension.</param>
        /// <param name="entry">The fix, new or from the cache.</param>
        /// <param name="fromCache">Whether the fix comes from the cache.</param>
        private static void Announce(string name, CacheEntry entry, bool fromCache)
        {
            StatusBoard.Fixed(StatusBoard.Extensions, name, entry.Summary ?? "none needed", entry.Warn, fromCache,
                entry.DataHash != null);
            if (entry.Summary != null)
            {
                var message = name + ": " + entry.Summary + (fromCache ? " (from cache)" : string.Empty);
                if (entry.Warn)
                {
                    PortLog.Warning(message);
                }
                else
                {
                    PortLog.Info(message);
                }
            }

            if (fromCache && entry.LastFailed)
            {
                PortLog.Warning(name + ": the last time it was loaded like this: " + entry.LastOutcome);
            }
        }

        /// <summary>Whether the engine changed anything in the assembly.</summary>
        /// <param name="report">What the engine did.</param>
        /// <returns>True when at least one change was made: the copy differs from the input.</returns>
        private static bool Changed(PatchReport report)
        {
            return report.Mapped.Count + report.Neutralized.Count + report.Stubbed.Count + report.Relocated.Count
                + report.Retargeted.Count + report.AccessGranted.Count + report.Dropped.Count
                + report.AttributeFixes.Count + report.VersionUpdates.Count + report.RemovedReferences.Count
                + report.Unnested + report.Opened > 0;
        }

        /// <summary>The report written next to the fixed copy: one section per kind of change.</summary>
        /// <param name="report">What the engine did.</param>
        /// <returns>The lines of the report: a "---" heading per section not empty, then its items.</returns>
        private static IEnumerable<string> Report(PatchReport report)
        {
            var sections = new[]
            {
                Tuple.Create("Errors (not fixed)", report.Errors),
                Tuple.Create("Not found on Ferrite (not fixed)", report.Unresolved),
                Tuple.Create("Unity types remapped to Ferrite", report.Mapped),
                Tuple.Create("Unity types with no counterpart, neutralized", report.Neutralized),
                Tuple.Create("Calls turned into no-ops (degraded features)", report.Stubbed),
                Tuple.Create("Conversion operators moved to the type that declares them in Ferrite", report.Relocated),
                Tuple.Create(".NET types that live in another assembly on .NET 11, retargeted", report.Retargeted),
                Tuple.Create("Assemblies whose non-public members it uses (IgnoresAccessChecksTo added)", report.AccessGranted),
                Tuple.Create("Oxide/Unity JSON converters removed", report.Dropped),
                Tuple.Create("Attributes fixed", report.AttributeFixes),
                Tuple.Create("Reference versions aligned", report.VersionUpdates),
                Tuple.Create("Unity references removed", report.RemovedReferences),
                Tuple.Create("Strings that name Unity (reflection? check by hand)", report.StringHits),
                Tuple.Create("Resources that look like embedded assemblies (not converted)", report.Resources)
            };

            foreach (var section in sections.Where(s => s.Item2.Count > 0))
            {
                yield return "--- " + section.Item1;
                foreach (var item in section.Item2)
                {
                    yield return "    " + item;
                }
            }

            if (report.Unnested > 0)
            {
                yield return "--- Types nested in <Module> moved to the top level: " + report.Unnested;
            }
        }

        /// <summary>Deletes a temporary file, if it exists; one in use is left for the next start.</summary>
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
                // Left in data/FerritePort/temp: removed on the next start.
            }
        }

        /// <summary>Removes what an earlier run left in data/FerritePort/temp.</summary>
        public static void CleanTemp()
        {
            var temp = Path.Combine(ServerPaths.WorkDir, "temp");
            if (!Directory.Exists(temp))
            {
                return;
            }

            foreach (var file in Directory.GetFiles(temp))
            {
                TryDelete(file);
            }
        }
    }
}
