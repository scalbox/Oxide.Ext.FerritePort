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
        /// Required plugin file -> the hash of its source and its fix for the check, made once per
        /// fixer: a plugin required by many is fixed once, as in the converter.
        /// </summary>
        private readonly Dictionary<string, Tuple<string, PluginFixResult>> _requiredFixes =
            new Dictionary<string, Tuple<string, PluginFixResult>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>A '// Requires:' line, as the converter reads it.</summary>
        private static readonly System.Text.RegularExpressions.Regex RequiresLine =
            new System.Text.RegularExpressions.Regex(@"(?m)^\s*//\s*Requires:\s*(\w+)");

        /// <summary>
        /// A documentation comment that names UnityEngine in a cref. When the name has three parts
        /// or more (UnityEngine.UI.Image), or is among a method's parameters, Ferrite's fixer stops
        /// on it with an InvalidCastException, and the framework goes on with the file as it was.
        /// On the other names, which this matches too, running it again changes nothing else.
        /// </summary>
        private static readonly System.Text.RegularExpressions.Regex UnityInCref =
            new System.Text.RegularExpressions.Regex(@"(?m)^[ \t]*(///|/?\*).*\bcref\s*=\s*[""'][^""'\r\n]*\bUnityEngine\b");

        /// <summary>A plugin another one requires, directly or through a third.</summary>
        private sealed class RequiredPlugin
        {
            /// <summary>Its name, as the '// Requires:' line gives it.</summary>
            public string Name;

            /// <summary>Its source in the plugins folder, or null when it is not there.</summary>
            public string Path;

            /// <summary>The plugin that requires it, or null when it is required directly.</summary>
            public string Through;
        }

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
                StatusBoard.FixerFailed(StatusBoard.Plugins, Path.GetFileName(fileName), exception);
                return data;
            }
        }

        /// <summary>
        /// <see cref="Fix"/> for a source given as text, as Carbon passes it. Never throws.
        /// </summary>
        /// <param name="fileName">The plugin's file name.</param>
        /// <param name="text">The source after ModFix; null is handed back.</param>
        /// <param name="symbols">The preprocessor symbols the fixer compiles with; null for none.</param>
        /// <param name="references">The paths of the references; null for none.</param>
        /// <returns>The fixed source, or <paramref name="text"/> when nothing is applied.</returns>
        public string FixText(string fileName, string text, IEnumerable<string> symbols, IEnumerable<string> references)
        {
            if (text == null)
            {
                return null;
            }

            var data = Encoding.UTF8.GetBytes(text);
            var result = Fix(fileName, data, symbols, references);
            return ReferenceEquals(result, data) ? text : Encoding.UTF8.GetString(result);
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

            var text = Encoding.UTF8.GetString(data);
            var ownPath = Path.Combine(ServerPaths.PluginsDir, name);
            var required = RequiredPlugins(text, ownPath);

            // The same source (after ModFix), extension, engines, defines, references and
            // required plugins give the same result: it is taken from the cache, without building
            // the fixer.
            var key = Fingerprint.Of(data) + "|" + Fingerprint.Versions + "|" + string.Join(",", defines)
                + "|" + ReferenceStamp(referencePaths)
                + "|" + string.Join(",", required.Select(r => r.Name + "=" + (r.Path != null ? Fingerprint.Of(File.ReadAllBytes(r.Path)) : "missing")));
#if CARBON
            key += "|" + CarbonPlugins.Recipe;
#endif
            CacheEntry cached;
            byte[] cachedData;
            if (FixCache.TryGet(StatusBoard.Plugins, name, key, out cached, out cachedData))
            {
                Announce(name, cached, true);
                return cachedData ?? data;
            }

            var fixer = GetFixer(referencePaths, defines);

            // The plugins it requires join the check, fixed, as the converter does: without them
            // their types show up as errors. They are not written nor given to the framework,
            // which compiles each one in its turn.
            var extraSources = new List<string>();
            var requiredLines = new List<string>();
            foreach (var item in required)
            {
                var through = item.Through != null ? " (through " + item.Through + ")" : string.Empty;
                if (item.Path == null)
                {
                    requiredLines.Add("Requires " + item.Name + through + ": not found in " + ServerPaths.PluginsHint
                        + ", errors on its types are expected");
                    continue;
                }

                var requiredResult = RequiredFix(fixer, item.Path, new List<string> { ownPath });
                extraSources.Add(requiredResult.Text);
                requiredLines.Add("Requires " + item.Name + through + ": " + ServerPaths.PluginsHint + "/" + item.Name
                    + ".cs, fixed for the check only, errors of its own: " + requiredResult.Errors.Count);
            }

            // ModFix already ran in the framework: the fixer adds only the converter's own fixes.
            // Not when it stopped on a documentation comment that names UnityEngine, which leaves
            // the whole file without its fixes: it runs again, after the engine fixed the comment.
            var result = UnityInCref.IsMatch(text)
                ? FixWithModFix(fixer, name, text, extraSources.ToArray())
                : fixer.Fix(name, text, extraSources.ToArray(), false);
            var errorsLeft = result.Errors.Count;
#if CARBON
            // Carbon compiles the plugin: what counts is what the Carbon check reports (every error
            // Carbon would give, the converter's "Carbon errors" column), not the compilation as
            // Oxide, which also misses what only Oxide needs (Oxide.Ext.CarbonAliases, ...).
            if (result.CarbonChecked)
            {
                errorsLeft = result.CarbonErrors.Count;
            }
#endif
            var entry = new CacheEntry { Key = key, ErrorsLeft = errorsLeft };
            var report = requiredLines.Concat(Report(result)).ToArray();
            var reportPath = ServerPaths.ReportHint(StatusBoard.Plugins, name);
            byte[] fixedData = null;

            // What the converter shows in yellow ("To check:" in the report): what the fixer, or
            // ModFix when it ran again, saw and could not fix by itself, to check by hand.
            var toCheck = result.Notes.Count + ToReview(result).Count();
            var checkText = toCheck > 0 ? ", " + toCheck + " to check by hand" : string.Empty;
            // When ModFix ran again inside the fixer, what it fixed counts too, one per kind of fix.
            var fixes = result.Fixes.Count + result.ModFixApplied.Count;

            // No fix of its own: what changed is only where 'using Ferrite;' sits (an info note),
            // which matters to Oxide's own check and not to the compiler. The source goes on as
            // it came.
            if (result.Text == text || fixes == 0)
            {
                if (errorsLeft > 0)
                {
                    // Nothing applies, and it does not compile on Ferrite: the framework will say why.
                    entry.Summary = "no fix applies, " + errorsLeft + " errors left" + checkText + ", see " + reportPath;
                    entry.Warn = true;
                }
                else if (toCheck > 0)
                {
                    entry.Summary = "no fix needed" + checkText + ", see " + reportPath;
                    entry.Warn = true;
                }
            }
            else if (!result.LinesPreserved)
            {
                entry.Summary = "fixes discarded, they would move line numbers; compiled as it is" + checkText
                    + ", see " + reportPath;
                entry.Warn = true;
                report = new[] { "Not applied: these fixes would move line numbers." }.Concat(report).ToArray();
            }
            else
            {
                fixedData = Encoding.UTF8.GetBytes(result.Text);
                entry.Fixes = fixes;
                entry.Approximate = result.Fixes.Count(f => f.Approximate);
                entry.Summary = entry.Fixes + " fixes"
                    + (entry.Approximate > 0 ? " (" + entry.Approximate + " approximate)" : string.Empty)
                    + (entry.ErrorsLeft > 0 ? ", " + entry.ErrorsLeft + " errors left" : string.Empty)
                    + checkText + ", see " + reportPath;
                entry.Warn = entry.ErrorsLeft > 0 || entry.Approximate > 0 || toCheck > 0;
            }

            FixCache.Store(StatusBoard.Plugins, name, entry, fixedData, report);
            Announce(name, entry, false);
            return fixedData ?? data;
        }

        /// <summary>
        /// Runs the fixer with ModFix in it, as the converter does. If ModFix stops on something
        /// else too, the converter's own fixes still apply.
        /// </summary>
        /// <param name="fixer">The fixer of this compilation.</param>
        /// <param name="name">The plugin's file name.</param>
        /// <param name="text">Its source, as the framework passed it.</param>
        /// <param name="extraSources">The sources of the plugins it requires.</param>
        /// <returns>What the fixer did.</returns>
        private static PluginFixResult FixWithModFix(FerritePluginFixer fixer, string name, string text, string[] extraSources)
        {
            try
            {
                return fixer.Fix(name, text, extraSources, true);
            }
            catch (Exception exception)
            {
                PortLog.Warning(name + ": Ferrite's fixer stops on it (" + exception.Message + "), only FerritePort's fixes are applied");
                return fixer.Fix(name, text, extraSources, false);
            }
        }

        /// <summary>
        /// The warnings ModFix gave when it ran again inside the fixer, without those the fixes
        /// already answer. The framework's log lacks them, because its own run stopped before.
        /// </summary>
        /// <param name="result">What the fixer returned for the plugin.</param>
        /// <returns>The warnings to check by hand; none when ModFix ran in the framework only.</returns>
        private static IEnumerable<ModFixFinding> ToReview(PluginFixResult result)
        {
            return result.ModFixFindings.Where(f => f.Resolved == null);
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
        /// The plugins a source requires, directly and through the ones it requires, each once,
        /// as the converter finds them (Get-RequiredPlugins): the '// Requires: X' lines, X.cs in
        /// the plugins folder.
        /// </summary>
        /// <param name="text">The plugin's source.</param>
        /// <param name="path">The plugin's own file, so that it is not counted among its requirements.</param>
        /// <returns>The required plugins, in the order they are found.</returns>
        private static List<RequiredPlugin> RequiredPlugins(string text, string path)
        {
            var list = new List<RequiredPlugin>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { path };
            var pending = new Queue<Tuple<string, string>>();
            pending.Enqueue(Tuple.Create(text, (string)null));
            while (pending.Count > 0)
            {
                var current = pending.Dequeue();
                foreach (System.Text.RegularExpressions.Match match in RequiresLine.Matches(current.Item1))
                {
                    var name = match.Groups[1].Value;
                    var candidate = System.IO.Path.Combine(ServerPaths.PluginsDir, name + ".cs");
                    var found = File.Exists(candidate) ? candidate : null;
                    if (!seen.Add(found ?? "?" + name))
                    {
                        continue;
                    }

                    list.Add(new RequiredPlugin { Name = name, Path = found, Through = current.Item2 });
                    if (found != null)
                    {
                        pending.Enqueue(Tuple.Create(File.ReadAllText(found), name));
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// A required plugin, fixed for the check with the sources of what it requires in turn,
        /// as the converter does (Get-RequiredFix). Its source is read from the file, so ModFix
        /// runs on it too. Fixed once per fixer and per content of the file.
        /// </summary>
        /// <param name="fixer">The fixer of the plugin being checked.</param>
        /// <param name="path">The required plugin's file.</param>
        /// <param name="stack">
        /// The plugins being fixed above this one: a circular requirement joins as it is.
        /// </param>
        /// <returns>
        /// Its fix; on a failure, a result whose text is the file as it is, with no errors.
        /// </returns>
        private PluginFixResult RequiredFix(FerritePluginFixer fixer, string path, List<string> stack)
        {
            var text = File.ReadAllText(path);
            var hash = Fingerprint.Of(Encoding.UTF8.GetBytes(text));
            Tuple<string, PluginFixResult> known;
            if (_requiredFixes.TryGetValue(path, out known) && known.Item1 == hash)
            {
                return known.Item2;
            }

            PluginFixResult fixedResult;
            try
            {
                var own = new List<string>();
                foreach (var item in RequiredPlugins(text, path).Where(r => r.Path != null))
                {
                    if (stack.Contains(item.Path, StringComparer.OrdinalIgnoreCase))
                    {
                        // A circular requirement: that plugin is being fixed above this one, so
                        // its source joins as it is.
                        own.Add(File.ReadAllText(item.Path));
                    }
                    else
                    {
                        own.Add(RequiredFix(fixer, item.Path, stack.Concat(new[] { path }).ToList()).Text);
                    }
                }

                fixedResult = fixer.Fix(System.IO.Path.GetFileName(path), text, own.ToArray(), true);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not fix " + System.IO.Path.GetFileName(path) + " for the check of the plugins that require it;"
                    + " its source joins as it is", exception);
                fixedResult = new PluginFixResult { Text = text };
            }

            _requiredFixes[path] = Tuple.Create(hash, fixedResult);
            return fixedResult;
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
#if CARBON
            // On Carbon the extensions are referenced as fixed (fixed/extensions), and the Carbon
            // check reads Carbon's own assemblies and packages.
            var own = new[]
            {
                ServerPaths.FerriteBin, ServerPaths.OxideDir, ServerPaths.UserExtensions,
                ServerPaths.FixedDir(StatusBoard.Extensions), Carbon.Core.Defines.GetManagedFolder(),
                Carbon.Core.Defines.GetLibFolder(), Carbon.Core.Defines.GetPackagesFolder()
            };
#else
            var own = new[] { ServerPaths.FerriteBin, ServerPaths.OxideDir, ServerPaths.UserExtensions, ServerPaths.LoadedDir };
#endif
            var folders = own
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
#if CARBON
            // Then the plugin is compiled as Carbon does, and what only Carbon refuses is fixed
            // too, as the converter does with -SkipCarbon left off. Without the check the fixes
            // made for Oxide still apply.
            try
            {
                fixer.Carbon = new CarbonCheck(Directory.GetFiles(ServerPaths.RuntimeDir, "*.dll"), ferriteBin,
                    Carbon.Core.Defines.GetManagedFolder(), CarbonPlugins.ExtensionPaths(),
                    OperatingSystem.IsWindows());
                foreach (var note in fixer.Carbon.Notes)
                {
                    PortLog.Warning("Carbon check: " + note);
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not prepare the Carbon check: plugins are fixed as for Oxide only", exception);
            }
#endif

            _fixer = fixer;
            _fixerKey = key;
            // The fixes of the required plugins were made with the old fixer.
            _requiredFixes.Clear();
            return fixer;
        }

        /// <summary>
        /// The lines of a plugin's report: each fix with its line, rule and the line before and
        /// after, then what ModFix fixed when it ran again, the notes, the points to check and the
        /// errors left.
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

            foreach (var applied in result.ModFixApplied)
            {
                yield return "Ferrite's fixer, run again: " + applied;
            }

            foreach (var note in result.InfoNotes)
            {
                yield return "Note: " + note;
            }

            foreach (var note in result.Notes)
            {
                yield return "To check: " + note;
            }

            foreach (var finding in ToReview(result))
            {
                yield return "To check: Ferrite's fixer says: " + finding.Text;
            }

#if CARBON
            if (result.CarbonChecked)
            {
                // On Carbon the errors that count are Carbon's; those of the compilation as Oxide
                // follow, for reference.
                foreach (var error in result.CarbonErrors)
                {
                    yield return "Error left: line " + error.Line + ", column " + error.Column + ": " + error.Id + " " + error.Message;
                }

                foreach (var error in result.Errors)
                {
                    yield return "Compiled as Oxide would (does not count on Carbon): line " + error.Line + ", column "
                        + error.Column + ": " + error.Id + " " + error.Message;
                }

                yield break;
            }
#endif
            foreach (var error in result.Errors)
            {
                yield return "Error left: line " + error.Line + ", column " + error.Column + ": " + error.Id + " " + error.Message;
            }
        }
    }
}
