using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Oxide.Core;
using Oxide.Core.Extensions;
using Oxide.Core.Plugins;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Ports Unity-era plugins and extensions to Ferrite while Oxide loads them, with the engines
    /// of rust-ferrite-port: the same fixes as its converters, applied at load time.
    /// </summary>
    public class FerritePortExtension : Extension
    {
        /// <summary>Made by Oxide when it loads the DLL.</summary>
        /// <param name="manager">Oxide's extension manager, which loads this extension.</param>
        public FerritePortExtension(ExtensionManager manager) : base(manager)
        {
        }

        /// <summary>The name Oxide shows for this extension.</summary>
        public override string Name => "FerritePort";

        /// <summary>The author Oxide shows for this extension.</summary>
        public override string Author => "Scalbox";

        /// <summary>The version of the DLL, which the release build takes from the git tag.</summary>
        public override VersionNumber Version
        {
            get
            {
                var version = typeof(FerritePortExtension).Assembly.GetName().Version;
                return new VersionNumber(version.Major, version.Minor, version.Build);
            }
        }

        /// <summary>
        /// Starts FerritePort when Oxide loads it: the log, the status, the Unity assemblies, the
        /// self-repair, the status command and the load hooks; then rescues the extensions that
        /// failed before it loaded, and moves the DLL into Oxide's folder.
        /// </summary>
        public override void Load()
        {
            Directory.CreateDirectory(ServerPaths.WorkDir);
            var config = PortConfig.Current;
            PortFileLog.Start(config.LogDays, "FerritePort " + PortInfo.VersionText + ", engines of rust-ferrite-port "
                + PortInfo.EnginesVersion + ", Oxide " + OxideMod.Version + ", " + RuntimeInformation.OSDescription);
            PortLog.Info("Version " + PortInfo.VersionText + ", engines of rust-ferrite-port " + PortInfo.EnginesVersion);
            if (config.IgnoredPlugins.Count + config.IgnoredExtensions.Count > 0)
            {
                PortLog.Info("Left alone, as " + ServerPaths.ConfigHint + " says: "
                    + string.Join(", ", config.IgnoredExtensions.Concat(config.IgnoredPlugins)));
            }

            AssemblyFixes.CleanTemp();
            AssemblyFixes.OwnFile = Path.GetFullPath(Filename);
            UnityAssemblies.Prepare();
            StatusBoard.Save();
            SelfRepair.Start();
            WatchOutcomes();
            Manager.RegisterPluginLoader(new FerritePortPluginLoader());
            if (LoadHooks.Install())
            {
                LoadedCopies.StoreEarlier(Manager);
                RescueEarlierExtensions();

                // Only with the hooks in: Oxide may still have to load these files from its
                // folder, and the hook on LoadExtension tells it to skip them once moved.
                StrayExtensions.MoveAll(false);
            }

            SelfInstall.Run(Filename);
        }

        /// <summary>
        /// All extensions are loaded: Oxide has written its warnings about them, and the Unity
        /// assemblies can be updated without racing a fix.
        /// </summary>
        public override void OnModLoad()
        {
            LoadHooks.StopFilteringLog();
            StrayExtensions.ExtensionsLoaded = true;
            try
            {
                LoadedCopies.RemoveStale();
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not clean data/FerritePort/loaded", exception);
            }

            UnityAssemblies.CheckForUpdates();
        }

        /// <summary>
        /// The server is stopping: removes the hooks and the log watch, stops the self-repair,
        /// and closes the status and the log file.
        /// </summary>
        public override void OnShutdown()
        {
            LoadHooks.Uninstall();
            try
            {
                Interface.Oxide.RootLogger.RemoveLogger(_logWatch);
                Interface.Oxide.RootPluginManager.OnPluginAdded -= OnPluginAdded;
                Interface.Oxide.RootPluginManager.OnPluginRemoved -= OnPluginRemoved;
            }
            catch (Exception)
            {
                // The server is stopping: nothing more to watch.
            }

            SelfRepair.Stop();
            StatusBoard.Stop();
            PortFileLog.Stop();
        }

        /// <summary>The logger added to Oxide's root logger; removed again at shutdown.</summary>
        private LogWatch _logWatch;

        /// <summary>
        /// Follows what happens to the files after they are fixed: Oxide's log (compile and
        /// hook errors) and the plugins it adds and removes.
        /// </summary>
        private void WatchOutcomes()
        {
            try
            {
                _logWatch = new LogWatch();
                Interface.Oxide.RootLogger.AddLogger(_logWatch);
                Interface.Oxide.RootPluginManager.OnPluginAdded += OnPluginAdded;
                Interface.Oxide.RootPluginManager.OnPluginRemoved += OnPluginRemoved;
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not follow what happens to the fixed files; fixes still apply", exception);
            }
        }

        /// <summary>A plugin was loaded: the status records it.</summary>
        /// <param name="plugin">The plugin Oxide added.</param>
        private static void OnPluginAdded(Plugin plugin)
        {
            StatusBoard.PluginAdded(plugin.Name, plugin.Filename, plugin.Title);
        }

        /// <summary>A plugin was unloaded: the status records it, unless the server is stopping.</summary>
        /// <param name="plugin">The plugin Oxide removed.</param>
        private static void OnPluginRemoved(Plugin plugin)
        {
            // Oxide unloads every plugin when the server stops: the status keeps how each one
            // did while the server ran, and says when it stopped.
            if (Interface.Oxide.IsShuttingDown)
            {
                return;
            }

            StatusBoard.PluginRemoved(plugin.Filename);
        }

        /// <summary>
        /// Oxide loads oxide/extensions in the order the file system lists it, alphabetical on
        /// Windows but not on Linux: the extensions listed before this one went through Ferrite's
        /// fixer alone. Until this one moves into Oxide's folder (SelfInstall) those that were
        /// not loaded are loaded again, now with the fixes, under a temporary name
        /// (ExtensionRescue). Those that were loaded are running and cannot be replaced.
        /// </summary>
        private void RescueEarlierExtensions()
        {
            var own = Path.GetFullPath(Filename);
            var files = Directory.GetFiles(ServerPaths.UserExtensions, "Oxide.*.dll").Select(Path.GetFullPath).ToArray();
            var ownIndex = Array.FindIndex(files, f => string.Equals(f, own, StringComparison.OrdinalIgnoreCase));
            if (ownIndex <= 0)
            {
                return;
            }

            var loadedFiles = new HashSet<string>(
                Manager.GetAllExtensions().Where(e => e.Filename != null).Select(e => Path.GetFullPath(e.Filename)),
                StringComparer.OrdinalIgnoreCase);
            var loadedAssemblies = new HashSet<string>(
                AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name),
                StringComparer.OrdinalIgnoreCase);

            var toRescue = new List<string>();
            for (var i = 0; i < ownIndex; i++)
            {
                var file = files[i];
                if (loadedFiles.Contains(file) || AssemblyFixes.IsLeftAlone(file))
                {
                    continue;
                }

                // Its assembly loaded, then its own code failed: that code may have changed the
                // game already, and a second copy would run next to it.
                if (loadedAssemblies.Contains(AssemblyNameOf(file)))
                {
                    PortLog.Warning(Path.GetFileName(file) + " was loaded before FerritePort and failed while starting:"
                        + " it is fixed at the next start");
                    continue;
                }

                toRescue.Add(file);
            }

            foreach (var file in ExtensionRescue.Plan(toRescue))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                PortLog.Info(Path.GetFileName(file) + " was not loaded before FerritePort started: loading it again with the fixes, as "
                    + (ExtensionRescue.RenamedTo(name) ?? name) + " until the next start");
                Manager.LoadExtension(file);
            }
        }

        /// <summary>The name of the assembly in a file, which a renamed file does not have.</summary>
        /// <param name="file">The extension's file.</param>
        /// <returns>Its assembly name; the file name without .dll when it cannot be read.</returns>
        private static string AssemblyNameOf(string file)
        {
            try
            {
                return System.Reflection.AssemblyName.GetAssemblyName(file).Name;
            }
            catch (Exception)
            {
                // Not readable: ExtensionRescue says so, and skips it.
                return Path.GetFileNameWithoutExtension(file);
            }
        }
    }
}
