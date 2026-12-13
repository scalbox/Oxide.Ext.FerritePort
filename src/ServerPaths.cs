using System.IO;
using System.Runtime.InteropServices;
using Oxide.Core;

namespace Oxide.Ext.FerritePort
{
    /// <summary>The folders of the running server the engines need, and the extension's own.</summary>
    internal static class ServerPaths
    {
        /// <summary>
        /// The name of this extension's file. It must not change between versions: the copy in
        /// Oxide's folder and a new one put in oxide/extensions are the same extension to Oxide.
        /// </summary>
        public const string OwnFileName = "Oxide.Ext.FerritePort.dll";

        /// <summary>Ferrite's bin: the folder of Ferrite.Mods.Fix.dll.</summary>
        public static string FerriteBin
        {
            get { return Path.GetDirectoryName(typeof(Ferrite.Mods.ModFix).Assembly.Location); }
        }

        /// <summary>Oxide's own folder, the one of Oxide.Core.dll.</summary>
        public static string OxideDir
        {
            get { return Interface.Oxide.ExtensionDirectory; }
        }

        /// <summary>The folder of the user's extensions, oxide/extensions.</summary>
        public static string UserExtensions
        {
            get { return Interface.Oxide.UserExtensionDirectory; }
        }

        /// <summary>The Microsoft.NETCore.App folder of the runtime the server runs on.</summary>
        public static string RuntimeDir
        {
            get { return RuntimeEnvironment.GetRuntimeDirectory(); }
        }

        /// <summary>
        /// oxide/data/FerritePort: the status, the fixed copies and their reports, the Unity
        /// assemblies, the tools, the cache. All of it is made again when deleted.
        /// </summary>
        public static string WorkDir
        {
            get { return Path.Combine(Interface.Oxide.DataDirectory, "FerritePort"); }
        }

        /// <summary>oxide/data/FerritePort/fixed/{kind}: the fixed copies and their reports.</summary>
        /// <param name="kind">The subfolder: plugins or extensions.</param>
        /// <returns>The folder's full path; it is not created here.</returns>
        public static string FixedDir(string kind)
        {
            return Path.Combine(WorkDir, "fixed", kind);
        }

        /// <summary>
        /// oxide/data/FerritePort/loaded: the extensions exactly as they were loaded, after every
        /// fix. Oxide compiles plugins against these instead of the original files.
        /// </summary>
        public static string LoadedDir
        {
            get { return Path.Combine(WorkDir, "loaded"); }
        }

        /// <summary>A path as the log shows it: from the server's folder, with forward slashes.</summary>
        /// <param name="path">The full path of a file or folder.</param>
        /// <returns>
        /// The path relative to the server's folder, or <paramref name="path"/> as it is on failure.
        /// </returns>
        public static string Hint(string path)
        {
            try
            {
                return Path.GetRelativePath(Interface.Oxide.RootDirectory, path).Replace('\\', '/');
            }
            catch (System.Exception)
            {
                return path;
            }
        }

        /// <summary>Where a file's report is, as the log and the status show it.</summary>
        /// <param name="kind">The subfolder of fixed/: plugins or extensions.</param>
        /// <param name="name">The file's name, such as MyPlugin.cs; the report adds .txt to it.</param>
        /// <returns>
        /// The report's path from the oxide folder, such as data/FerritePort/fixed/plugins/MyPlugin.cs.txt.
        /// </returns>
        public static string ReportHint(string kind, string name)
        {
            return "data/FerritePort/fixed/" + kind + "/" + name + ".txt";
        }

        /// <summary>oxide/config/FerritePort.json: the options, next to those of the plugins.</summary>
        public static string ConfigFile
        {
            get { return Path.Combine(Interface.Oxide.ConfigDirectory, "FerritePort.json"); }
        }

        /// <summary>The configuration file as the log and the status name it.</summary>
        public const string ConfigHint = "config/FerritePort.json";

        /// <summary>oxide/logs/FerritePort: FerritePort's own log, one file a day, next to Oxide's.</summary>
        public static string LogsDir
        {
            get { return Path.Combine(Interface.Oxide.LogDirectory, "FerritePort"); }
        }

        /// <summary>oxide/data/FerritePort/tools: DepotDownloader, downloaded when needed.</summary>
        public static string ToolsDir
        {
            get { return Path.Combine(WorkDir, "tools"); }
        }

        /// <summary>oxide/data/FerritePort/unity: where the Unity assemblies are downloaded or copied.</summary>
        public static string UnityDir
        {
            get { return Path.Combine(WorkDir, "unity"); }
        }

        /// <summary>
        /// The RustDedicated_Data/Managed assemblies of the Unity-based server. Only extensions
        /// need them, to see what the Unity types they use were: Ferrite does not have them.
        /// A download keeps Steam's layout, unity/RustDedicated_Data/Managed; DLLs copied by
        /// hand may also sit in unity/ itself.
        /// </summary>
        public static string UnityManaged
        {
            get
            {
                var downloaded = Path.Combine(UnityDir, "RustDedicated_Data", "Managed");
                return File.Exists(Path.Combine(downloaded, "UnityEngine.CoreModule.dll")) ? downloaded : UnityDir;
            }
        }
    }
}
