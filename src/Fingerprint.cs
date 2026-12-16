using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Hashes that say whether a fix made earlier still holds: the file itself, and the files
    /// the fix depends on, stamped by name, size and last write time (reading them all would
    /// cost more than fixing again).
    /// </summary>
    internal static class Fingerprint
    {
        /// <summary>SHA-256 of some bytes, in upper-case hex.</summary>
        /// <param name="data">The bytes to hash.</param>
        /// <returns>The hash as 64 hex digits.</returns>
        public static string Of(byte[] data)
        {
            return Convert.ToHexString(SHA256.HashData(data));
        }

        /// <summary>SHA-256 of a text, encoded as UTF-8, in upper-case hex.</summary>
        /// <param name="text">The text to hash.</param>
        /// <returns>The hash as 64 hex digits.</returns>
        public static string Of(string text)
        {
            return Of(Encoding.UTF8.GetBytes(text));
        }

        /// <summary>Stamp of a set of files: changes when one is added, removed or rewritten.</summary>
        /// <param name="paths">
        /// The files, in any order: they are sorted by path. A missing file counts by its name alone.
        /// </param>
        /// <returns>The hash of the name, size and last write time of every file.</returns>
        public static string OfFiles(IEnumerable<string> paths)
        {
            var builder = new StringBuilder();
            foreach (var path in paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                var info = new FileInfo(path);
                builder.Append(info.Name).Append('|');
                if (info.Exists)
                {
                    builder.Append(info.Length).Append('|').Append(info.LastWriteTimeUtc.Ticks);
                }

                builder.Append('\n');
            }

            return Of(builder.ToString());
        }

        /// <summary>
        /// Stamp of the DLLs of a folder, or of nothing when the folder is missing. The file named
        /// exceptName does not count: this extension's own, which moves into Oxide's folder by
        /// itself and must not make every fix look out of date.
        /// </summary>
        /// <param name="folder">The folder; not searched in its subfolders.</param>
        /// <param name="pattern">The file pattern, for example "*.dll".</param>
        /// <param name="exceptName">A file name to leave out, or null to count every file.</param>
        /// <returns>The stamp of the matching files, or "none" when the folder is missing.</returns>
        public static string OfFolder(string folder, string pattern, string exceptName = null)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return "none";
            }

            var files = Directory.GetFiles(folder, pattern)
                .Where(f => exceptName == null || !string.Equals(Path.GetFileName(f), exceptName, StringComparison.OrdinalIgnoreCase));
            return OfFiles(files);
        }

        /// <summary>
        /// What every fix depends on: this extension and the engines it carries. The module's id
        /// comes last: the build is deterministic, so it changes only when the DLL does, and a
        /// build with other engines under the same version numbers still starts a new cache.
        /// </summary>
        public static string Versions
        {
            get
            {
                var assembly = typeof(Fingerprint).Assembly;
                return assembly.GetName().Version + "/" + PortInfo.EnginesVersion + "/" + assembly.ManifestModule.ModuleVersionId.ToString("N");
            }
        }
    }
}
