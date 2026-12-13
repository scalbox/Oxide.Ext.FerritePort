using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The Unity types Ferrite lacks, rebuilt at the end of a plugin when it uses them. The list
    /// and the sources are common/shims of rust-ferrite-port, embedded in the DLL: shims.json says
    /// which names insert each group, one .cs file per group holds its source.
    /// </summary>
    internal static class ShimCatalog
    {
        /// <summary>One entry of shims.json.</summary>
        public sealed class Shim
        {
            /// <summary>The group's name: the fixer inserts each group once per plugin.</summary>
            public string Key { get; set; }

            /// <summary>The .cs file in common/shims that holds the group's source.</summary>
            public string File { get; set; }

            /// <summary>
            /// The missing type names (or Type.Member) that insert the group when a plugin uses them.
            /// </summary>
            public string[] Triggers { get; set; }

            /// <summary>
            /// Whether the rebuilt types only approximate Unity's: the fixes they make are reported
            /// as approximate.
            /// </summary>
            public bool Approximate { get; set; }

            /// <summary>
            /// The start of a using directive the plugin must already have for the group to be
            /// inserted, for names too common to be enough alone; null for none.
            /// </summary>
            public string RequiredUsing { get; set; }
        }

        /// <summary>The embedded resource that holds shims.json.</summary>
        private const string ListResource = "Shims.shims.json";

        /// <summary>Gives every shim to the fixer, formatted as the converter does.</summary>
        /// <param name="fixer">The plugin fixer, just built, that gets the shims.</param>
        public static void AddTo(RustFerritePort.FerritePluginFixer fixer)
        {
            var assembly = typeof(ShimCatalog).Assembly;
            List<Shim> shims;
            using (var stream = assembly.GetManifestResourceStream(ListResource))
            {
                if (stream == null)
                {
                    PortLog.Warning("shims.json is missing from the extension: no Unity type is rebuilt in plugins");
                    return;
                }

                shims = JsonSerializer.Deserialize<List<Shim>>(stream);
            }

            foreach (var shim in shims)
            {
                var source = ReadResource("Shims." + shim.File);
                if (source == null)
                {
                    PortLog.Warning("Shim " + shim.File + " is missing from the extension: plugins that need it stay unfixed");
                    continue;
                }

                // Appended after the end of the file: the engine indents it and uses the plugin's
                // own line endings, so it gets '\n' only, without the final one.
                var lines = source.TrimEnd().Split('\n').Select(line => line.TrimEnd('\r', ' ', '\t'));
                fixer.AddShim(shim.Key, string.Join(",", shim.Triggers ?? new string[0]), string.Join("\n", lines),
                    shim.Approximate, shim.RequiredUsing ?? string.Empty);
            }
        }

        /// <summary>Reads a text resource embedded in this DLL.</summary>
        /// <param name="name">The resource's name, such as Shims.MyShim.cs.</param>
        /// <returns>The resource's text, or null when the DLL has no such resource.</returns>
        private static string ReadResource(string name)
        {
            using (var stream = typeof(ShimCatalog).Assembly.GetManifestResourceStream(name))
            {
                if (stream == null)
                {
                    return null;
                }

                using (var reader = new StreamReader(stream))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
