using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// What happened to every plugin and extension FerritePort saw since the server started:
    /// what was fixed, whether Ferrite's fixer accepted it, whether Oxide loaded it, and the
    /// errors it raised afterwards. Written to oxide/data/FerritePort/status.txt and shown by
    /// the ferriteport.status command. The outcome is also kept in the fix cache, so that the
    /// next start can say how the same fix did last time.
    /// </summary>
    internal static class StatusBoard
    {
        /// <summary>The kind of the records of plugins (.cs files).</summary>
        public const string Plugins = "plugins";

        /// <summary>The kind of the records of extensions (Oxide.Ext.*.dll files).</summary>
        public const string Extensions = "extensions";

        /// <summary>
        /// What happened to one file in its latest load. Every event has its own time: a file is
        /// fixed, judged by ModFix, loaded and fails at different moments, and a plugin can be
        /// reloaded hours after the start. Local time, as in the day's log, so that each line of
        /// the status matches a line of the log.
        /// </summary>
        private sealed class Record
        {
            /// <summary><see cref="Plugins"/> or <see cref="Extensions"/>.</summary>
            public string Kind;

            /// <summary>The file name, for example MyPlugin.cs.</summary>
            public string Name;

            /// <summary>What FerritePort's fixes did to the file, in one line.</summary>
            public string Fixes;

            /// <summary>When the fixes were applied, or taken from the cache.</summary>
            public DateTime FixedAt;

            /// <summary>Whether the fixes left something that needs a look.</summary>
            public bool FixesWarn;

            /// <summary>Whether the fixed file came from the fix cache.</summary>
            public bool FromCache;

            /// <summary>Whether the fixes changed the file.</summary>
            public bool Changed;

            /// <summary>
            /// ModFix's verdict on an extension: "accepted" or "refused: " and the reason; null
            /// until it gives one, and for plugins.
            /// </summary>
            public string FerriteFixer;

            /// <summary>When ModFix gave its verdict.</summary>
            public DateTime FerriteFixerAt;

            /// <summary>
            /// Where the load stands: loading, loaded, reloaded, unloaded, or the failure.
            /// </summary>
            public string Outcome;

            /// <summary>When <see cref="Outcome"/> was last set.</summary>
            public DateTime OutcomeAt;

            /// <summary>Whether this load failed: the outcome then stays as it is.</summary>
            public bool Failed;

            /// <summary>How many errors the file raised after it was loaded.</summary>
            public int RuntimeErrors;

            /// <summary>The text of the last error raised after the load.</summary>
            public string LastRuntimeError;

            /// <summary>When the last error after the load was raised.</summary>
            public DateTime LastRuntimeErrorAt;

            /// <summary>
            /// Whether the file is listed under "Needs attention": warnings, failure or errors.
            /// </summary>
            public bool NeedsAttention
            {
                get { return FixesWarn || Failed || RuntimeErrors > 0; }
            }
        }

        /// <summary>The format of every time in the status, as in the day's log.</summary>
        private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        /// <summary>
        /// Guards the records, <see cref="LoadedBefore"/>, <see cref="PluginFiles"/>,
        /// <see cref="PluginTitles"/> and the stop time.
        /// </summary>
        private static readonly object Lock = new object();

        /// <summary>The record of every file, by kind and name (<see cref="Key"/>).</summary>
        private static readonly Dictionary<string, Record> Records = new Dictionary<string, Record>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Files loaded at least once since the start: loading one again is a reload.</summary>
        private static readonly HashSet<string> LoadedBefore = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>When the server stopped: the last status says so instead of "updated".</summary>
        private static DateTime? _stoppedAt;

        /// <summary>A moment as the status shows it, local time, as in the day's log.</summary>
        /// <param name="local">The moment, in local time.</param>
        /// <returns>The moment as yyyy-MM-dd HH:mm:ss.</returns>
        public static string Time(DateTime local)
        {
            return local.ToString(TimeFormat);
        }

        /// <summary>The time zone of the times in the status: "UTC+01:00".</summary>
        /// <returns>"UTC" with the sign and the hours and minutes of the local offset.</returns>
        private static string Zone()
        {
            var offset = TimeZoneInfo.Local.GetUtcOffset(DateTime.Now);
            return "UTC" + (offset < TimeSpan.Zero ? "-" : "+") + offset.ToString(@"hh\:mm");
        }

        /// <summary>When the server process started, as the status shows it.</summary>
        /// <returns>The start time, or "unknown" when the process does not say.</returns>
        private static string ServerStarted()
        {
            try
            {
                return Time(System.Diagnostics.Process.GetCurrentProcess().StartTime);
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        /// <summary>
        /// Plugin class name to file name, from the plugins Oxide added: hook errors name the class.
        /// </summary>
        private static readonly Dictionary<string, string> PluginFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Plugin title to file name: Carbon names the plugin by its title when a timer or a web
        /// request callback fails ("Timer of 5s has failed in 'My Plugin v1.0.0 by Me'").
        /// Looked up only when no class has the name.
        /// </summary>
        private static readonly Dictionary<string, string> PluginTitles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Writes status.txt once a burst of events is over (<see cref="ScheduleSave"/>).</summary>
        private static readonly Timer SaveTimer = new Timer(_ => Save(), null, Timeout.Infinite, Timeout.Infinite);

        /// <summary>oxide/data/FerritePort/status.txt.</summary>
        public static string StatusFile
        {
            get { return Path.Combine(ServerPaths.WorkDir, "status.txt"); }
        }

        /// <summary>The key of a file in <see cref="Records"/> and <see cref="LoadedBefore"/>.</summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        /// <returns>"kind/name".</returns>
        private static string Key(string kind, string name)
        {
            return kind + "/" + name;
        }

        /// <summary>
        /// A new load of a file: what was fixed. Earlier results of the same file are dropped.
        /// </summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        /// <param name="fixes">What the fixes did, in one line.</param>
        /// <param name="warn">Whether the fixes left something that needs a look.</param>
        /// <param name="fromCache">Whether the fixed file came from the fix cache.</param>
        /// <param name="changed">Whether the fixes changed the file.</param>
        public static void Fixed(string kind, string name, string fixes, bool warn, bool fromCache, bool changed)
        {
            lock (Lock)
            {
                var now = DateTime.Now;
                Records[Key(kind, name)] = new Record
                {
                    Kind = kind,
                    Name = name,
                    Fixes = fixes,
                    FixedAt = now,
                    FixesWarn = warn,
                    FromCache = fromCache,
                    Changed = changed,
                    Outcome = "loading",
                    OutcomeAt = now
                };
            }

            ScheduleSave();
        }

        /// <summary>
        /// A new load of a file on which FerritePort's own fixer stopped: it goes on as it is.
        /// </summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name; null or empty when it is not known: nothing is recorded.</param>
        /// <param name="exception">What stopped the fixer; the log has all of it.</param>
        public static void FixerFailed(string kind, string name, Exception exception)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            var message = exception.Message.Split('\n')[0].Trim();
            Fixed(kind, name, "not fixed, FerritePort's fixer stopped (" + exception.GetType().Name + ": " + message + "), see the log",
                true, false, false);
        }

        /// <summary>What Ferrite's own fixer (ModFix) said about an extension, after the fixes.</summary>
        /// <param name="name">The extension's file name.</param>
        /// <param name="accepted">Whether ModFix accepted the extension.</param>
        /// <param name="reason">Why ModFix refused it; not used when it was accepted.</param>
        public static void FerriteFixerVerdict(string name, bool accepted, string reason)
        {
            Record record;
            lock (Lock)
            {
                if (!Records.TryGetValue(Key(Extensions, name), out record))
                {
                    return;
                }

                record.FerriteFixer = accepted ? "accepted" : "refused: " + reason;
                record.FerriteFixerAt = DateTime.Now;
            }

            if (!accepted)
            {
                PortLog.Warning(name + ": refused by Ferrite's fixer"
                    + (record.Changed ? " even after FerritePort's fixes" : string.Empty) + ": " + reason);
                Failed(Extensions, name, "refused by Ferrite's fixer: " + reason);
            }

            ScheduleSave();
        }

        /// <summary>
        /// Loaded: "reloaded" for a file already loaded since the start, and the temporary name
        /// of an extension rescued under one (ExtensionRescue).
        /// </summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        public static void Loaded(string kind, string name)
        {
            bool again;
            lock (Lock)
            {
                again = !LoadedBefore.Add(Key(kind, name));
            }

            var outcome = again ? "reloaded" : "loaded";
#if OXIDE
            if (kind == Extensions)
            {
                var renamed = ExtensionRescue.RenamedTo(Path.GetFileNameWithoutExtension(name));
                if (renamed != null)
                {
                    outcome += " as " + renamed + " until the next start";
                }
            }
#endif

            SetOutcome(kind, name, outcome, false);
        }

        /// <summary>A failure of this load: it is kept even if a later event says otherwise.</summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        /// <param name="what">What failed, as the status shows it.</param>
        public static void Failed(string kind, string name, string what)
        {
            SetOutcome(kind, name, what, true);
        }

        /// <summary>Unloaded by Oxide; not shown when this load had already failed.</summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        public static void Unloaded(string kind, string name)
        {
            SetOutcome(kind, name, "unloaded", false);
        }

        /// <summary>
        /// Sets where the load of a file stands, in the status and in the fix cache. Nothing
        /// changes for a file with no record, or whose load already failed, unless the outcome is
        /// the detail of that failure.
        /// </summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        /// <param name="outcome">The outcome, as the status shows it.</param>
        /// <param name="failed">Whether the outcome is a failure.</param>
        private static void SetOutcome(string kind, string name, string outcome, bool failed)
        {
            lock (Lock)
            {
                Record record;
                if (!Records.TryGetValue(Key(kind, name), out record))
                {
                    return;
                }

                // After a failure the outcome stays: the first failure is the cause, what
                // follows (unloaded, not loaded) is usually its consequence. Its own detail does
                // replace it: Carbon writes "failed to compile" and the compiler's error apart.
                if (record.Failed && !(failed && outcome.StartsWith(record.Outcome + ": ", StringComparison.Ordinal)))
                {
                    return;
                }

                record.Outcome = outcome;
                record.Failed = failed;
                record.OutcomeAt = DateTime.Now;
            }

            FixCache.SetOutcome(kind, name, outcome, failed);
            ScheduleSave();
        }

        /// <summary>An error the file raised after it was loaded, for example in a hook.</summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        /// <param name="text">The error, in one line.</param>
        public static void RuntimeError(string kind, string name, string text)
        {
            bool first;
            lock (Lock)
            {
                Record record;
                if (!Records.TryGetValue(Key(kind, name), out record))
                {
                    return;
                }

                record.RuntimeErrors++;
                record.LastRuntimeError = text;
                record.LastRuntimeErrorAt = DateTime.Now;
                first = record.RuntimeErrors == 1 && !record.Failed;
            }

            if (first)
            {
                FixCache.SetOutcome(kind, name, "loaded, then errors at run time: " + text, true);
            }

            ScheduleSave();
        }

        /// <summary>
        /// The framework added a plugin: it is loaded, and its class name and title are kept to
        /// find its file when an error names the plugin.
        /// </summary>
        /// <param name="pluginName">The plugin's class name.</param>
        /// <param name="fileName">The plugin's file, with or without its folder.</param>
        /// <param name="title">The plugin's title, or null.</param>
        public static void PluginAdded(string pluginName, string fileName, string title)
        {
            if (string.IsNullOrEmpty(pluginName) || string.IsNullOrEmpty(fileName))
            {
                return;
            }

            var name = Path.GetFileName(fileName);
            lock (Lock)
            {
                PluginFiles[pluginName] = name;
                if (!string.IsNullOrEmpty(title))
                {
                    PluginTitles[title] = name;
                }
            }

            Loaded(Plugins, name);
        }

        /// <summary>Oxide removed a plugin: it is unloaded.</summary>
        /// <param name="fileName">The plugin's file, with or without its folder.</param>
        public static void PluginRemoved(string fileName)
        {
            if (!string.IsNullOrEmpty(fileName))
            {
                Unloaded(Plugins, Path.GetFileName(fileName));
            }
        }

        /// <summary>The file of a plugin, from its class name, its script name or its title.</summary>
        /// <param name="pluginName">The plugin's class name, script name or title.</param>
        /// <returns>The file name the framework gave for it, or the name with ".cs" when it is not known.</returns>
        public static string PluginFile(string pluginName)
        {
            lock (Lock)
            {
                string file;
                if (PluginFiles.TryGetValue(pluginName, out file) || PluginTitles.TryGetValue(pluginName, out file))
                {
                    return file;
                }

                return pluginName + ".cs";
            }
        }

        /// <summary>Whether FerritePort has seen a file since the server started.</summary>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        /// <param name="name">The file name.</param>
        /// <returns>True when the status has a record of it.</returns>
        public static bool Has(string kind, string name)
        {
            lock (Lock)
            {
                return Records.ContainsKey(Key(kind, name));
            }
        }

        /// <summary>The assembly names of the extensions FerritePort changed.</summary>
        /// <returns>The file names without ".dll", for example Oxide.Ext.MyExtension.</returns>
        public static string[] ChangedExtensions()
        {
            lock (Lock)
            {
                return Records.Values
                    .Where(r => r.Kind == Extensions && r.Changed)
                    .Select(r => Path.GetFileNameWithoutExtension(r.Name))
                    .ToArray();
            }
        }

        /// <summary>
        /// The status as text: versions, server start, what needs attention, the files left
        /// alone, the Unity assemblies, then every extension and plugin.
        /// </summary>
        /// <returns>The lines of status.txt, also shown by the ferriteport.status command.</returns>
        public static string[] Lines()
        {
            lock (Lock)
            {
                var lines = new List<string>
                {
                    "FerritePort " + PortInfo.VersionText + " for " + PortInfo.Framework
                        + ", engines of rust-ferrite-port " + PortInfo.EnginesVersion,
                    "Server started " + ServerStarted()
                        + (_stoppedAt.HasValue ? ", stopped " + Time(_stoppedAt.Value) : ", updated " + Time(DateTime.Now))
                        + " (times are " + Zone() + ")",
                    string.Empty
                };

                var attention = Records.Values.Where(r => r.NeedsAttention).OrderBy(r => r.Name).ToArray();
                lines.Add(attention.Length == 0
                    ? "Nothing needs attention."
                    : "Needs attention: " + string.Join(", ", attention.Select(r => r.Name)));

                var config = PortConfig.Current;
                if (config.IgnoredPlugins.Count + config.IgnoredExtensions.Count > 0)
                {
                    lines.Add("Left alone (" + ServerPaths.ConfigHint + "): "
                        + string.Join(", ", config.IgnoredExtensions.Concat(config.IgnoredPlugins)));
                }

                lines.Add("Unity assemblies: " + UnityAssemblies.Describe());
#if CARBON
                lines.Add("Oxide for Ferrite's assemblies: " + OxidePackage.Describe());
#endif

                AddSection(lines, "Extensions", Extensions);
                AddSection(lines, "Plugins", Plugins);
                return lines.ToArray();
            }
        }

        /// <summary>
        /// Adds the section of one kind of file: a title with the count, then each file with its
        /// fixes, ModFix's verdict, load and errors at run time. Called with the lock held.
        /// </summary>
        /// <param name="lines">The status lines to add to.</param>
        /// <param name="title">The section's title, "Extensions" or "Plugins".</param>
        /// <param name="kind"><see cref="Plugins"/> or <see cref="Extensions"/>.</param>
        private static void AddSection(List<string> lines, string title, string kind)
        {
            var records = Records.Values.Where(r => r.Kind == kind).OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            lines.Add(string.Empty);
            lines.Add(title + " (" + records.Length + ")");
            foreach (var record in records)
            {
                lines.Add("  " + record.Name + (record.NeedsAttention ? "  [needs attention]" : string.Empty));
                lines.Add("    fixes:          " + Time(record.FixedAt) + "  " + record.Fixes
                    + (record.FromCache ? " (from cache)" : string.Empty));
                if (record.FerriteFixer != null)
                {
                    lines.Add("    Ferrite fixer:  " + Time(record.FerriteFixerAt) + "  " + record.FerriteFixer);
                }

                lines.Add("    load:           " + Time(record.OutcomeAt) + "  " + record.Outcome);
                lines.Add("    run time:       " + (record.RuntimeErrors == 0
                    ? "no errors"
                    : Time(record.LastRuntimeErrorAt) + "  " + record.RuntimeErrors + " errors, last: " + record.LastRuntimeError));
            }
        }

        /// <summary>Writes status.txt 2 s after the last event, not at every event.</summary>
        private static void ScheduleSave()
        {
            // Many events come in bursts (a whole start, a hook failing every frame): one write.
            SaveTimer.Change(2000, Timeout.Infinite);
        }

        /// <summary>Writes status.txt now.</summary>
        public static void Save()
        {
            try
            {
                var lines = Lines();
                Directory.CreateDirectory(ServerPaths.WorkDir);
                File.WriteAllLines(StatusFile, lines, new UTF8Encoding(false));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // Written again on the next change.
            }
        }

        /// <summary>The server is stopping: the last write, which says when.</summary>
        public static void Stop()
        {
            SaveTimer.Change(Timeout.Infinite, Timeout.Infinite);
            lock (Lock)
            {
                _stoppedAt = DateTime.Now;
            }

            Save();
        }
    }
}
