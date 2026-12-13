using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Oxide.Ext.FerritePort
{
    /// <summary>What a fix produced, remembered for the next load of the same file.</summary>
    internal sealed class CacheEntry
    {
        /// <summary>Hash of the input and of everything the fix depends on.</summary>
        public string Key { get; set; }

        /// <summary>Hash of the fixed copy; null when the input is used as it is.</summary>
        public string DataHash { get; set; }

        /// <summary>Whether a report was written next to the copy, in fixed/{kind}/{name}.txt.</summary>
        public bool HasReport { get; set; }

        /// <summary>How many fixes were made.</summary>
        public int Fixes { get; set; }

        /// <summary>How many of those fixes are approximate (plugins only): worth a check by hand.</summary>
        public int Approximate { get; set; }

        /// <summary>How many errors the fix could not solve.</summary>
        public int ErrorsLeft { get; set; }

        /// <summary>One line for the log and the status: what was done, or why nothing was.</summary>
        public string Summary { get; set; }

        /// <summary>Whether Summary is a warning (errors left, approximate fixes, not fixable).</summary>
        public bool Warn { get; set; }

        /// <summary>How the file did the last time it was loaded with this fix.</summary>
        public string LastOutcome { get; set; }

        /// <summary>Whether LastOutcome is a failure: refused, not compiled, not loaded, errors in hooks.</summary>
        public bool LastFailed { get; set; }

        /// <summary>When LastOutcome was recorded, in UTC; null before the first load.</summary>
        public DateTime? LastOutcomeTime { get; set; }
    }

    /// <summary>
    /// Fixes made earlier, so that a start with nothing new skips the engines. An entry holds
    /// while its key matches: the same input, the same extension and engines, the same server
    /// assemblies. When anything changes (the plugin, Ferrite, Oxide, the engines) the key
    /// changes and the file is fixed again from the original.
    ///
    /// The fixed copy itself is the one in oxide/data/FerritePort/fixed/{kind}; the entry, in
    /// cache/{kind}/{name}.json, holds the key and the hash of that copy, so a copy edited by
    /// hand is never served: it is fixed again.
    /// </summary>
    internal static class FixCache
    {
        /// <summary>Taken around every read and write: loads can run on several threads.</summary>
        private static readonly object Lock = new object();

        /// <summary>Where the entry of a file is kept: cache/{kind}/{name}.json.</summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <returns>The full path of the entry.</returns>
        private static string EntryPath(string kind, string name)
        {
            return Path.Combine(ServerPaths.WorkDir, "cache", kind, name + ".json");
        }

        /// <summary>Where the fixed copy of a file is kept: fixed/{kind}/{name}.</summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <returns>The full path of the fixed copy; its report is the same path plus .txt.</returns>
        private static string CopyPath(string kind, string name)
        {
            return Path.Combine(ServerPaths.FixedDir(kind), name);
        }

        /// <summary>
        /// The entry for this key, if any. data is the fixed copy, or null when the input is
        /// used as it is.
        /// </summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <param name="key">The key of the input as it is now.</param>
        /// <param name="entry">The entry found, or null.</param>
        /// <param name="data">
        /// The fixed copy, or null when the input is used as it is or nothing was found.
        /// </param>
        /// <returns>
        /// True when an entry with this key exists and its copy and report are still on disk,
        /// unchanged.
        /// </returns>
        public static bool TryGet(string kind, string name, string key, out CacheEntry entry, out byte[] data)
        {
            entry = null;
            data = null;
            lock (Lock)
            {
                var found = Read(kind, name);
                if (found == null || found.Key != key)
                {
                    return false;
                }

                // A copy or a report deleted by hand: the file is fixed again, which writes them.
                var copy = CopyPath(kind, name);
                if (found.HasReport && !File.Exists(copy + ".txt"))
                {
                    return false;
                }

                if (found.DataHash != null)
                {
                    if (!File.Exists(copy))
                    {
                        return false;
                    }

                    var bytes = File.ReadAllBytes(copy);
                    if (Fingerprint.Of(bytes) != found.DataHash)
                    {
                        return false;
                    }

                    data = bytes;
                }

                entry = found;
                return true;
            }
        }

        /// <summary>
        /// Remembers a fix. With data, the fixed copy and its report are written next to it;
        /// without, any older copy is removed, since the input is now used as it is.
        /// </summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <param name="entry">The entry to keep; its DataHash and HasReport are set here.</param>
        /// <param name="data">The fixed copy, or null when the input is used as it is.</param>
        /// <param name="report">The lines of the report, or null or empty when there is none.</param>
        public static void Store(string kind, string name, CacheEntry entry, byte[] data, string[] report)
        {
            lock (Lock)
            {
                try
                {
                    var copy = CopyPath(kind, name);
                    if (data != null)
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(copy));
                        File.WriteAllBytes(copy, data);
                        File.WriteAllLines(copy + ".txt", report, new UTF8Encoding(false));
                        entry.DataHash = Fingerprint.Of(data);
                        entry.HasReport = true;
                    }
                    else
                    {
                        entry.DataHash = null;
                        Delete(copy);
                        entry.HasReport = report != null && report.Length > 0;
                        if (entry.HasReport)
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(copy));
                            File.WriteAllLines(copy + ".txt", report, new UTF8Encoding(false));
                        }
                        else
                        {
                            Delete(copy + ".txt");
                        }
                    }

                    Write(kind, name, entry);
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    PortLog.Warning("Could not save the fix of " + name + ": " + exception.Message);
                }
            }
        }

        /// <summary>Records how the file did when it was loaded, for the next start.</summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <param name="outcome">How it did, in one line.</param>
        /// <param name="failed">Whether that is a failure.</param>
        public static void SetOutcome(string kind, string name, string outcome, bool failed)
        {
            lock (Lock)
            {
                try
                {
                    var entry = Read(kind, name);
                    if (entry == null || (entry.LastOutcome == outcome && entry.LastFailed == failed))
                    {
                        return;
                    }

                    entry.LastOutcome = outcome;
                    entry.LastFailed = failed;
                    entry.LastOutcomeTime = DateTime.UtcNow;
                    Write(kind, name, entry);
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    // Only the next start's hint is lost.
                }
            }
        }

        /// <summary>Reads the entry of a file.</summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <returns>The entry, or null when it is missing or damaged.</returns>
        private static CacheEntry Read(string kind, string name)
        {
            var path = EntryPath(kind, name);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<CacheEntry>(File.ReadAllText(path));
            }
            catch (JsonException)
            {
                // A damaged entry is a missing one: the file is fixed again.
                return null;
            }
        }

        /// <summary>Writes the entry of a file as indented JSON, making its folder if needed.</summary>
        /// <param name="kind">The kind of file: plugins or extensions.</param>
        /// <param name="name">The file name, without folder.</param>
        /// <param name="entry">The entry to write.</param>
        private static void Write(string kind, string name, CacheEntry entry)
        {
            var path = EntryPath(kind, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true }));
        }

        /// <summary>Deletes a file, if it exists.</summary>
        /// <param name="path">The file to delete.</param>
        private static void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
