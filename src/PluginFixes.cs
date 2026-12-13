using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RustFerritePort;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The plugin fixes of rust-ferrite-port, applied to each source file Oxide is about to
    /// compile, after Ferrite's official fixer (ModFix), as the converter does.
    /// </summary>
    internal sealed class PluginFixes
    {
        /// <summary>The one instance: it keeps the fixer and the reference stamps between plugins.</summary>
        public static readonly PluginFixes Instance = new PluginFixes();

        /// <summary>
        /// Oxide publicizes every reference except these prefixes: those of
        /// Oxide.CompilerServices.PublicizerDefaults.IgnoredAssemblies, as in the converter.
        /// </summary>
        private static readonly string[] PublicizeIgnoredPrefixes =
        {
            "0Harmony", "System", "Microsoft", "mscorlib", "Unity", "Mono", "netstandard", "Oxide", "MySql.Data"
        };

        /// <summary>One plugin is fixed at a time: the fixer and the stamps are shared.</summary>
        private readonly object _lock = new object();

        /// <summary>Reference folders, joined -> their stamp, kept by <see cref="ReferenceStamp"/>.</summary>
        private readonly Dictionary<string, string> _referenceStamps = new Dictionary<string, string>();

        /// <summary>The last fixer built, for the references and defines of _fixerKey.</summary>
        private FerritePluginFixer _fixer;

        /// <summary>The references and defines <see cref="_fixer"/> was built for, joined.</summary>
        private string _fixerKey;

        /// <summary>
        /// The fixed source, or the given one when nothing changed or a fix would move line
        /// numbers. Never throws: the given source, already through ModFix, is then compiled.
        /// </summary>
        /// <param name="fileName">The plugin's file name, as Oxide passes it.</param>
        /// <param name="data">The source after ModFix, as UTF-8 bytes; null is handed back.</param>
        /// <param name="symbols">The preprocessor symbols Oxide compiles with; null for none.</param>
        /// <param name="references">The paths of the compilation's references; null for none.</param>
        /// <returns>
        /// The fixed source as UTF-8 bytes, or <paramref name="data"/> when the plugin is ignored,
        /// nothing is applied or a fix fails.
        /// </returns>
        public byte[] Fix(string fileName, byte[] data, IEnumerable<string> symbols, IEnumerable<string> references)
        {
            if (data == null)
            {
                return null;
            }

            try
            {
                if (PortConfig.Current.IsIgnored(StatusBoard.Plugins, fileName))
                {
                    return data;
                }

                lock (_lock)
                {
                    return FixLocked(fileName, data, symbols, references);
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not fix " + fileName + ", it is compiled as it is", exception);
                return data;
            }
        }

        /// <summary>
        /// The work of <see cref="Fix"/>, under the lock: takes the result from the cache when the
        /// key matches, otherwise runs the fixer, then stores the result and its report and
        /// announces it on the status board and in the log.
        /// </summary>
        /// <param name="fileName">The plugin's file name, as Oxide passes it.</param>
        /// <param name="data">The source after ModFix, as UTF-8 bytes; not null.</param>
        /// <param name="symbols">The preprocessor symbols Oxide compiles with; null for none.</param>
        /// <param name="references">
        /// The paths of the compilation's references; null for none. Those that do not exist are
        /// dropped.
        /// </param>
        /// <returns>
        /// The fixed source as UTF-8 bytes, or <paramref name="data"/> when nothing is applied.
        /// </returns>
        private byte[] FixLocked(string fileName, byte[] data, IEnumerable<string> symbols, IEnumerable<string> references)
        {
            var name = Path.GetFileName(fileName);
            var referencePaths = (references ?? Enumerable.Empty<string>()).Where(File.Exists).Distinct().ToArray();
            var defines = (symbols ?? Enumerable.Empty<string>()).ToArray();

            // The same source (after ModFix), extension, engines, defines and references give
            // the same result: it is taken from the cache, without building the fixer.
            var key = Fingerprint.Of(data) + "|" + Fingerprint.Versions + "|" + string.Join(",", defines)
                + "|" + ReferenceStamp(referencePaths);
            CacheEntry cached;
            byte[] cachedData;
            if (FixCache.TryGet(StatusBoard.Plugins, name, key, out cached, out cachedData))
            {
                Announce(name, cached, true);
                return cachedData ?? data;
            }

            var text = Encoding.UTF8.GetString(data);
            var fixer = GetFixer(referencePaths, defines);

            // ModFix already ran in Oxide.Ferrite: the fixer adds only the converter's own fixes.
            // '// Requires:' plugins are not passed: their types show up as errors left.
            var result = fixer.Fix(name, text, new string[0], false);
            var entry = new CacheEntry { Key = key, ErrorsLeft = result.Errors.Count };
            var report = Report(result).ToArray();
            var reportPath = ServerPaths.ReportHint(StatusBoard.Plugins, name);
            byte[] fixedData = null;

            if (result.Text == text)
            {
                if (result.Errors.Count > 0)
                {
                    // Nothing applies, and it does not compile on Ferrite: Oxide will say why.
                    entry.Summary = "no fix applies, " + result.Errors.Count + " errors left, see " + reportPath;
                    entry.Warn = true;
                }
            }
            else if (!result.LinesPreserved)
            {
                entry.Summary = "fixes discarded, they would move line numbers; compiled as it is";
                entry.Warn = true;
                report = new[] { "Not applied: these fixes would move line numbers." }.Concat(report).ToArray();
            }
            else
            {
                fixedData = Encoding.UTF8.GetBytes(result.Text);
                entry.Fixes = result.Fixes.Count;
                entry.Approximate = result.Fixes.Count(f => f.Approximate);
                entry.Summary = entry.Fixes + " fixes"
                    + (entry.Approximate > 0 ? " (" + entry.Approximate + " approximate)" : string.Empty)
                    + (entry.ErrorsLeft > 0 ? ", " + entry.ErrorsLeft + " errors left" : string.Empty)
                    + ", see " + reportPath;
                entry.Warn = entry.ErrorsLeft > 0 || entry.Approximate > 0;
            }

            FixCache.Store(StatusBoard.Plugins, name, entry, fixedData, report);
            Announce(name, entry, false);
            return fixedData ?? data;
        }

        /// <summary>
        /// Records what was done to a plugin on the status board and, when there is a summary, in
        /// the log: as a warning when it needs a look. From the cache it also recalls a failed
        /// last load.
        /// </summary>
        /// <param name="name">The plugin's file name, without folder.</param>
        /// <param name="entry">The outcome of the fixes, fresh or from the cache.</param>
        /// <param name="fromCache">Whether the outcome comes from the cache.</param>
        private static void Announce(string name, CacheEntry entry, bool fromCache)
        {
            StatusBoard.Fixed(StatusBoard.Plugins, name, entry.Summary ?? "none needed", entry.Warn, fromCache,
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

        /// <summary>
        /// The stamp of the folders the references come from, not of the references themselves.
        /// Oxide compiles plugins in batches and passes each one the references of the whole
        /// batch, so the same plugin gets a different list when it is compiled with other
        /// plugins: at another start, or when it is reloaded alone. Its own references are
        /// always in the list, and they all live in these folders, whose stamp changes only
        /// when a DLL in them is added, removed or rewritten. Computed once per set of folders:
        /// they do not change while plugins compile.
        /// </summary>
        /// <param name="referencePaths">The existing references of the compilation.</param>
        /// <returns>The stamps of the folders, joined, for the cache key.</returns>
        private string ReferenceStamp(string[] referencePaths)
        {
            var folders = new[] { ServerPaths.FerriteBin, ServerPaths.OxideDir, ServerPaths.UserExtensions, ServerPaths.LoadedDir }
                .Concat(referencePaths.Select(Path.GetDirectoryName))
                .Where(f => !string.IsNullOrEmpty(f))
                .Select(Path.GetFullPath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var key = string.Join("|", folders);
            string stamp;
            if (!_referenceStamps.TryGetValue(key, out stamp))
            {
                stamp = string.Join("|", folders.Select(f => Fingerprint.OfFolder(f, "*.dll", ServerPaths.OwnFileName)));
                _referenceStamps[key] = stamp;
            }

            return stamp;
        }

        /// <summary>
        /// The fixer, built once for a set of references: building it publicizes every reference,
        /// which takes seconds. Oxide passes the same set to every plugin of a compilation.
        /// </summary>
        /// <param name="referencePaths">The existing references of the compilation.</param>
        /// <param name="defines">The preprocessor symbols Oxide compiles with.</param>
        /// <returns>The fixer for these references and defines, with every shim added.</returns>
        private FerritePluginFixer GetFixer(string[] referencePaths, string[] defines)
        {
            var key = string.Join("|", referencePaths) + "#" + string.Join("|", defines);
            if (_fixer != null && _fixerKey == key)
            {
                return _fixer;
            }

            var ferriteBin = ServerPaths.FerriteBin;
            // ModFix also accepts folders: the two that Oxide passes to it on the server.
            var modFixReferences = new[] { ferriteBin, ServerPaths.OxideDir };
            // The bin DLLs that redefine types of Oxide.References are dropped, as Oxide does.
            var binReferences = referencePaths
                .Where(p => string.Equals(Path.GetDirectoryName(p), ferriteBin, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            var fixer = new FerritePluginFixer(referencePaths, modFixReferences, defines, PublicizeIgnoredPrefixes,
                modFixReferences, binReferences);
            ShimCatalog.AddTo(fixer);

            _fixer = fixer;
            _fixerKey = key;
            return fixer;
        }

        /// <summary>
        /// The lines of a plugin's report: each fix with its line, rule and the line before and
        /// after, then the notes, the points to check and the errors left.
        /// </summary>
        /// <param name="result">What the fixer returned for the plugin.</param>
        /// <returns>The report's lines, in that order.</returns>
        private static IEnumerable<string> Report(PluginFixResult result)
        {
            foreach (var fix in result.Fixes)
            {
                yield return "Line " + fix.Line + " [" + fix.Rule + "]" + (fix.Approximate ? " (approximate)" : string.Empty);
                yield return "  - " + fix.Before;
                yield return "  + " + fix.After;
            }

            foreach (var note in result.InfoNotes)
            {
                yield return "Note: " + note;
            }

            foreach (var note in result.Notes)
            {
                yield return "To check: " + note;
            }

            foreach (var error in result.Errors)
            {
                yield return "Error left: line " + error.Line + ", column " + error.Column + ": " + error.Id + " " + error.Message;
            }
        }
    }
}
