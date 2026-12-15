using System.IO;
using System.Runtime.InteropServices;
#if CARBON
using Carbon.Core;
#else
using Oxide.Core;
#endif

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The folders of the running server the engines need, and the extension's own: under oxide/
    /// on Oxide, under carbon/ on Carbon.
    /// </summary>
    internal static class ServerPaths
    {
        /// <summary>
        /// The name of this extension's file. It must not change between versions: the copy in
        /// the framework's own folder and a new one put among the extensions are the same
        /// extension to the framework.
        /// </summary>
#if CARBON
        public const string OwnFileName = "Carbon.Ext.FerritePort.dll";
#else
        public const string OwnFileName = "Oxide.Ext.FerritePort.dll";
#endif

        /// <summary>Ferrite's bin: the folder of Ferrite.Mods.Fix.dll.</summary>
        public static string FerriteBin
        {
            get { return Path.GetDirectoryName(typeof(Ferrite.Mods.ModFix).Assembly.Location); }
        }

        /// <summary>
        /// Oxide's assemblies, which the engines read: the extensions to fix are built against
        /// them. On Oxide its own folder, the one of Oxide.Core.dll. On Carbon the Oxide for
        /// Ferrite package FerritePort downloads into data/FerritePort/oxide (OxidePackage): read
        /// as references only, never loaded, except its publicizer.
        /// </summary>
        public static string OxideDir
        {
#if CARBON
            get { return Path.Combine(WorkDir, "oxide"); }
#else
            get { return Interface.Oxide.ExtensionDirectory; }
#endif
        }

        /// <summary>
        /// The framework's own folder, where this extension installs itself to load first:
        /// Oxide's folder on Oxide (oxide/.oxide on the egg), carbon/managed/packages on Carbon.
        /// </summary>
        public static string InstallDir
        {
#if CARBON
            get { return Defines.GetPackagesFolder(); }
#else
            get { return Interface.Oxide.ExtensionDirectory; }
#endif
        }

        /// <summary>The folder of the user's extensions: oxide/extensions or carbon/extensions.</summary>
        public static string UserExtensions
        {
#if CARBON
            get { return Defines.GetExtensionsFolder(); }
#else
            get { return Interface.Oxide.UserExtensionDirectory; }
#endif
        }

        /// <summary>
        /// The files of the user's extensions folder the framework loads: Oxide.*.dll on Oxide,
        /// every DLL on Carbon.
        /// </summary>
#if CARBON
        public const string ExtensionPattern = "*.dll";
#else
        public const string ExtensionPattern = "Oxide.*.dll";
#endif

        /// <summary>The user's extensions folder as the log names it.</summary>
#if CARBON
        public const string UserExtensionsHint = "carbon/extensions";
#else
        public const string UserExtensionsHint = "oxide/extensions";
#endif

        /// <summary>
        /// The folder of the plugins' sources: oxide/plugins or carbon/plugins. The plugins a
        /// plugin requires ('// Requires:') are looked for there.
        /// </summary>
        public static string PluginsDir
        {
#if CARBON
            get { return Defines.GetScriptsFolder(); }
#else
            get { return Interface.Oxide.PluginDirectory; }
#endif
        }

        /// <summary>The plugins folder as the reports name it.</summary>
#if CARBON
        public const string PluginsHint = "carbon/plugins";
#else
        public const string PluginsHint = "oxide/plugins";
#endif

        /// <summary>The Microsoft.NETCore.App folder of the runtime the server runs on.</summary>
        public static string RuntimeDir
        {
            get { return RuntimeEnvironment.GetRuntimeDirectory(); }
        }

        /// <summary>
        /// data/FerritePort: the status, the fixed copies and their reports, the Unity
        /// assemblies, the tools, the cache. All of it is made again when deleted.
        /// </summary>
        public static string WorkDir
        {
#if CARBON
            get { return Path.Combine(Defines.GetDataFolder(), "FerritePort"); }
#else
            get { return Path.Combine(Interface.Oxide.DataDirectory, "FerritePort"); }
#endif
        }

        /// <summary>data/FerritePort/fixed/{kind}: the fixed copies and their reports.</summary>
        /// <param name="kind">The subfolder: plugins or extensions.</param>
        /// <returns>The folder's full path; it is not created here.</returns>
        public static string FixedDir(string kind)
        {
            return Path.Combine(WorkDir, "fixed", kind);
        }

        /// <summary>
        /// data/FerritePort/loaded: the extensions exactly as they were loaded, after every fix.
        /// Oxide compiles plugins against these instead of the original files.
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
#if CARBON
                var root = Defines.GetRustRootFolder();
#else
                var root = Interface.Oxide.RootDirectory;
#endif
                return Path.GetRelativePath(root, path).Replace('\\', '/');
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
        /// The report's path from the framework's folder, such as
        /// data/FerritePort/fixed/plugins/MyPlugin.cs.txt.
        /// </returns>
        public static string ReportHint(string kind, string name)
        {
            return "data/FerritePort/fixed/" + kind + "/" + name + ".txt";
        }

        /// <summary>
        /// FerritePort.json, next to the configurations of the plugins: oxide/config on Oxide,
        /// carbon/configs on Carbon.
        /// </summary>
        public static string ConfigFile
        {
#if CARBON
            get { return Path.Combine(Defines.GetConfigsFolder(), "FerritePort.json"); }
#else
            get { return Path.Combine(Interface.Oxide.ConfigDirectory, "FerritePort.json"); }
#endif
        }

        /// <summary>The configuration file as the log and the status name it.</summary>
#if CARBON
        public const string ConfigHint = "configs/FerritePort.json";
#else
        public const string ConfigHint = "config/FerritePort.json";
#endif

        /// <summary>logs/FerritePort: FerritePort's own log, one file a day, next to the framework's.</summary>
        public static string LogsDir
        {
#if CARBON
            get { return Path.Combine(Defines.GetLogsFolder(), "FerritePort"); }
#else
            get { return Path.Combine(Interface.Oxide.LogDirectory, "FerritePort"); }
#endif
        }

        /// <summary>data/FerritePort/tools: DepotDownloader, downloaded when needed.</summary>
        public static string ToolsDir
        {
            get { return Path.Combine(WorkDir, "tools"); }
        }

        /// <summary>data/FerritePort/unity: where the Unity assemblies are downloaded or copied.</summary>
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
