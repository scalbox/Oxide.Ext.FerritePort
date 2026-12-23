using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// oxide/config/FerritePort.json. Written with the defaults when missing at start, and with
    /// the options in use when deleted while the server runs; read again whenever it changes, so
    /// a plugin added to IgnoredPlugins is left alone at its next reload.
    /// </summary>
    internal sealed class PortConfig
    {
        /// <summary>Download the Unity assemblies from Steam into unity/, and keep them up to date.</summary>
        public bool DownloadUnityAssemblies { get; set; } = true;

        /// <summary>Days of logs kept in logs/; 0 keeps them all.</summary>
        public int LogDays { get; set; } = 7;

        /// <summary>
        /// Plugins FerritePort leaves alone: no fix, no cache, no status. "MyPlugin" or "MyPlugin.cs".
        /// </summary>
        public List<string> IgnoredPlugins { get; set; } = new List<string>();

        /// <summary>
        /// Extensions FerritePort leaves alone. "Oxide.Ext.MyExtension" or "Oxide.Ext.MyExtension.dll".
        /// </summary>
        public List<string> IgnoredExtensions { get; set; } = new List<string>();

        /// <summary>Taken while the file is checked, read or written: any thread may ask for it.</summary>
        private static readonly object Lock = new object();

        /// <summary>The configuration in use; null until first asked for.</summary>
        private static PortConfig _current;

        /// <summary>The file's write time when last read or written; another one means it changed.</summary>
        private static DateTime _readTime;

        /// <summary>Indented JSON; comments and trailing commas are accepted when read.</summary>
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        /// <summary>The configuration, read again if the file changed since the last read.</summary>
        public static PortConfig Current
        {
            get
            {
                lock (Lock)
                {
                    try
                    {
                        var path = ServerPaths.ConfigFile;
                        if (!File.Exists(path))
                        {
                            var deleted = _current != null;
                            if (!deleted)
                            {
                                _current = new PortConfig();
                            }

                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            File.WriteAllText(path, JsonSerializer.Serialize(_current, Options));
                            _readTime = File.GetLastWriteTimeUtc(path);
                            if (deleted)
                            {
                                PortLog.Warning(ServerPaths.ConfigHint + " was deleted: written again with the options in use");
                            }

                            return _current;
                        }

                        var writeTime = File.GetLastWriteTimeUtc(path);
                        if (_current == null || writeTime != _readTime)
                        {
                            var reloaded = _current != null;
                            // The time is kept only once the file is read: one that is locked while
                            // a panel or an editor saves it is read again at the next access.
                            _current = Read(path);
                            _readTime = writeTime;
                            if (reloaded)
                            {
                                PortLog.Info(ServerPaths.ConfigHint + " read again");
                            }
                        }
                    }
                    catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                    {
                        if (_current == null)
                        {
                            PortLog.Warning("Could not read or write " + ServerPaths.ConfigHint + " (" + exception.Message + "): using the defaults");
                            _current = new PortConfig();
                        }
                    }

                    return _current;
                }
            }
        }

        /// <summary>
        /// Reads the file and trims the names in its lists. Invalid JSON gives the defaults, and the
        /// file stays as it is.
        /// </summary>
        /// <param name="path">The configuration file.</param>
        /// <returns>The options in the file, or the defaults when it is not valid JSON.</returns>
        private static PortConfig Read(string path)
        {
            try
            {
                var config = JsonSerializer.Deserialize<PortConfig>(File.ReadAllText(path), Options) ?? new PortConfig();
                config.IgnoredPlugins = Clean(config.IgnoredPlugins);
                config.IgnoredExtensions = Clean(config.IgnoredExtensions);
                return config;
            }
            catch (JsonException exception)
            {
                // The file is left as it is, for its owner to fix.
                PortLog.Warning(ServerPaths.ConfigHint + " is not valid JSON (" + exception.Message + "): using the defaults until it is fixed");
                return new PortConfig();
            }
        }

        /// <summary>Drops the empty names of a list and trims the others.</summary>
        /// <param name="names">The list as read from the file; null when missing.</param>
        /// <returns>A new list, empty when <paramref name="names"/> is null.</returns>
        private static List<string> Clean(List<string> names)
        {
            return (names ?? new List<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .ToList();
        }

        /// <summary>
        /// Whether a file is in IgnoredPlugins or IgnoredExtensions, with or without its extension.
        /// </summary>
        /// <param name="kind">
        /// <see cref="StatusBoard.Plugins"/> to look in IgnoredPlugins; anything else looks in
        /// IgnoredExtensions.
        /// </param>
        /// <param name="fileName">The file, with or without its folder.</param>
        /// <returns>True when the list holds its name, with or without the extension, in any case.</returns>
        public bool IsIgnored(string kind, string fileName)
        {
            var names = kind == StatusBoard.Plugins ? IgnoredPlugins : IgnoredExtensions;
            var name = Path.GetFileName(fileName);
            var bare = Path.GetFileNameWithoutExtension(fileName);
            return names.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, bare, StringComparison.OrdinalIgnoreCase));
        }
    }
}
