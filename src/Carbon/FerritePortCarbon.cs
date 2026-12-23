using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Carbon;
using Carbon.Commands;
using Carbon.Core;
using Carbon.Events;
using Carbon.Managers;
using Carbon.Plugins;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// FerritePort as a Carbon package, in carbon/managed/packages: Carbon loads its packages
    /// when it starts, before its extensions and its plugins, so every one of them is fixed.
    /// </summary>
    public sealed class FerritePortComponent : ICarbonComponent
    {
        /// <summary>Called by Carbon when it loads the package: nothing yet.</summary>
        /// <param name="args">Unused.</param>
        public void Awake(EventArgs args)
        {
        }

        /// <summary>Called by Carbon once the package is loaded: starts FerritePort.</summary>
        /// <param name="args">Unused.</param>
        public void OnLoaded(EventArgs args)
        {
            FerritePortCarbon.Start(Path.Combine(ServerPaths.InstallDir, ServerPaths.OwnFileName));
        }

        /// <summary>Called by Carbon when it unloads the package: stops FerritePort.</summary>
        /// <param name="args">Unused.</param>
        public void OnUnloaded(EventArgs args)
        {
            FerritePortCarbon.Stop();
        }

        /// <summary>Called by Carbon when the package is enabled: nothing to do.</summary>
        /// <param name="args">Unused.</param>
        public void OnEnable(EventArgs args)
        {
        }

        /// <summary>Called by Carbon when the package is disabled: nothing to do.</summary>
        /// <param name="args">Unused.</param>
        public void OnDisable(EventArgs args)
        {
        }
    }

    /// <summary>
    /// FerritePort put in carbon/extensions, as any other extension. There it starts at once,
    /// loads again the extensions that failed before it, and moves itself into
    /// carbon/managed/packages, from where it loads first at the next starts. A new version put
    /// there while the package runs replaces the package.
    /// </summary>
    public sealed class FerritePortCarbonExtension : ICarbonExtension
    {
        /// <summary>Called by Carbon when it loads the extension: nothing yet.</summary>
        /// <param name="args">Unused.</param>
        public void Awake(EventArgs args)
        {
        }

        /// <summary>Called by Carbon once the extension is loaded: starts FerritePort and installs it.</summary>
        /// <param name="args">Carbon's event arguments: their payload is the file it loaded.</param>
        public void OnLoaded(EventArgs args)
        {
            var carbonArgs = args as CarbonEventArgs;
            var file = carbonArgs != null ? carbonArgs.Payload as string : null;
            FerritePortCarbon.StartFromExtensions(file ?? Path.Combine(ServerPaths.UserExtensions, ServerPaths.OwnFileName));
        }

        /// <summary>Called by Carbon when it unloads the extension: nothing to undo.</summary>
        /// <param name="args">Unused.</param>
        public void OnUnloaded(EventArgs args)
        {
        }
    }

    /// <summary>What FerritePort does on Carbon when it starts and stops.</summary>
    internal static class FerritePortCarbon
    {
        /// <summary>The command's name, as typed in the console, RCON or an admin's F1 console.</summary>
        public const string StatusCommand = "ferriteport.status";

        /// <summary>Whether FerritePort is running.</summary>
        private static bool _started;

        /// <summary>
        /// Whether the server is stopping: Carbon unloads every plugin then, and the status keeps
        /// how each one did while the server ran.
        /// </summary>
        private static volatile bool _stopping;

        /// <summary>Carbon's line before it unloads every plugin to stop the server.</summary>
        public const string ShutdownLine = "Shutting down Carbon";

        /// <summary>
        /// The server is stopping (Carbon wrote <see cref="ShutdownLine"/>): the status says when.
        /// Carbon does not unload its packages when the server stops, so <see cref="Stop"/> is
        /// not called then. What happens after this line (an error while plugins unload) is
        /// still recorded and written.
        /// </summary>
        public static void MarkStopping()
        {
            if (_stopping)
            {
                return;
            }

            _stopping = true;
            StatusBoard.Stop();
        }

        /// <summary>
        /// Whether the server is stopping: Carbon said so in its log, or Rust's
        /// Application.isQuitting is set.
        /// </summary>
        private static bool Stopping
        {
            get
            {
                if (_stopping)
                {
                    return true;
                }

                try
                {
                    var application = HarmonyLib.AccessTools.TypeByName("Rust.Application");
                    var quitting = application != null ? HarmonyLib.AccessTools.Field(application, "isQuitting") : null;
                    return quitting != null && quitting.GetValue(null) is bool value && value;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Starts FerritePort: the log, Oxide's assemblies for the engines, the status, the Unity
        /// assemblies, the self-repair, the log watch, the hooks and the status command.
        /// </summary>
        /// <param name="ownFile">The file Carbon loaded this package from: never fixed.</param>
        public static void Start(string ownFile)
        {
            if (_started)
            {
                return;
            }

            _started = true;
            try
            {
                Directory.CreateDirectory(ServerPaths.WorkDir);
                var config = PortConfig.Current;
                PortFileLog.Start(config.LogDays, "FerritePort " + PortInfo.VersionText + ", engines of rust-ferrite-port "
                    + PortInfo.EnginesVersion + ", Carbon " + typeof(Community).Assembly.GetName().Version + ", "
                    + RuntimeInformation.OSDescription);
                PortLog.Info("Version " + PortInfo.VersionText + ", engines of rust-ferrite-port " + PortInfo.EnginesVersion);
                if (config.IgnoredPlugins.Count + config.IgnoredExtensions.Count > 0)
                {
                    PortLog.Info("Left alone, as " + ServerPaths.ConfigHint + " says: "
                        + string.Join(", ", config.IgnoredExtensions.Concat(config.IgnoredPlugins)));
                }

                AssemblyFixes.CleanTemp();
                AssemblyFixes.OwnFile = Path.GetFullPath(ownFile);
                OxidePackage.Prepare();
                UnityAssemblies.Prepare();
                StatusBoard.Save();
                SelfRepair.Start();
                CarbonLogWatch.Start();
                WatchPlugins();
                CarbonHooks.Install();
                RegisterCommand();
                Services.Events.Subscribe(CarbonEvent.OnServerInitialized, args => OnServerInitialized());
            }
            catch (Exception exception)
            {
                // Whatever started keeps working; Carbon goes on as without FerritePort.
                PortLog.Error("Could not start completely", exception);
            }
        }

        /// <summary>The server has started: the downloads are brought up to date in the background.</summary>
        private static void OnServerInitialized()
        {
            try
            {
                OxidePackage.CheckForUpdates();
                UnityAssemblies.CheckForUpdates();
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not check the downloads for updates", exception);
            }
        }

        /// <summary>
        /// The server is stopping: removes the hooks and the log watch, stops the self-repair,
        /// and closes the status and the log file.
        /// </summary>
        public static void Stop()
        {
            if (!_started)
            {
                return;
            }

            _started = false;
            CarbonHooks.Uninstall();
            try
            {
                CarbonLogWatch.Stop();
            }
            catch (Exception)
            {
                // The server is stopping: nothing more to watch.
            }

            SelfRepair.Stop();
            StatusBoard.Stop();
            PortFileLog.Stop();
        }

        /// <summary>
        /// Loaded from carbon/extensions. When the package is not running, FerritePort starts
        /// now: the extensions Carbon loads after this one are fixed, and those it tried before
        /// and did not load are loaded again, fixed; the plugins that failed before it are
        /// compiled again once all are loaded. Then the DLL moves into carbon/managed/packages.
        /// When the package runs already, this is a new version: it only replaces the package,
        /// and runs from the next start.
        /// </summary>
        /// <param name="loadedFrom">The file Carbon loaded the extension from.</param>
        public static void StartFromExtensions(string loadedFrom)
        {
            var update = _started;
            if (!update)
            {
                Start(loadedFrom);
                RescueEarlierExtensions(loadedFrom);
                Services.Events.Subscribe(CarbonEvent.AllPluginsLoaded, args => RescueEarlierPlugins());
            }

            InstallFrom(loadedFrom, update);
        }

        /// <summary>
        /// Copies the DLL into carbon/managed/packages and removes it from carbon/extensions. From
        /// the next start Carbon loads it as a package, before every extension and plugin. A
        /// failure leaves it in carbon/extensions, where it keeps working from the second
        /// position on.
        /// </summary>
        /// <param name="loadedFrom">The file Carbon loaded the extension from.</param>
        /// <param name="update">Whether the package was running already: this is a new version.</param>
        private static void InstallFrom(string loadedFrom, bool update)
        {
            var installed = Path.Combine(ServerPaths.InstallDir, ServerPaths.OwnFileName);
            try
            {
                var temp = installed + ".new";
                File.WriteAllBytes(temp, File.ReadAllBytes(loadedFrom));
                File.Move(temp, installed, true);
                // Carbon read the whole file before loading it: nothing holds it open.
                File.Delete(loadedFrom);
                PortLog.Info(update
                    ? "Updated " + ServerPaths.Hint(installed) + " and removed it from " + ServerPaths.UserExtensionsHint
                        + ": the new version runs from the next start"
                    : "Installed " + ServerPaths.Hint(installed) + " and removed it from " + ServerPaths.UserExtensionsHint
                        + ": from the next start it loads before every extension and plugin");
            }
            catch (Exception exception)
            {
                PortLog.Warning("Could not move " + ServerPaths.OwnFileName + " into " + ServerPaths.Hint(ServerPaths.InstallDir)
                    + " (" + exception.Message + "): " + (update
                        ? "the version already there keeps running, and the update is tried again at the next start"
                        : "it keeps loading from " + ServerPaths.UserExtensionsHint
                          + ", and the extensions that fail before it are loaded again, fixed, at every start"));
            }
        }

        /// <summary>
        /// The extensions Carbon tried before this one in the same round, and did not load: ModFix
        /// refused them, or Carbon could not write them. Nothing of theirs runs, so they are loaded
        /// again, now with the fixes. Those that were loaded are running and cannot be replaced.
        /// </summary>
        /// <param name="own">The file Carbon loaded this extension from.</param>
        private static void RescueEarlierExtensions(string own)
        {
            try
            {
                var manager = Services.Assemblies.Extensions;
                // ExtensionManager._created: the files of this round, in the order Carbon loads them.
                var created = HarmonyLib.AccessTools.Field(typeof(ExtensionManager), "_created")?.GetValue(manager)
                    as System.Collections.Generic.List<string>;
                if (created == null)
                {
                    PortLog.Warning("This Carbon does not say which extensions it loaded before FerritePort:"
                        + " those that failed are fixed at the next start");
                    return;
                }

                var ownFull = Path.GetFullPath(own);
                var index = created.FindIndex(f => string.Equals(Path.GetFullPath(f), ownFull, StringComparison.OrdinalIgnoreCase));
                if (index <= 0)
                {
                    return;
                }

                var loaded = new System.Collections.Generic.HashSet<string>(
                    AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name), StringComparer.OrdinalIgnoreCase);
                foreach (var file in created.Take(index).ToArray())
                {
                    if (!File.Exists(file) || AssemblyFixes.IsLeftAlone(file))
                    {
                        continue;
                    }

                    string assemblyName;
                    try
                    {
                        assemblyName = System.Reflection.AssemblyName.GetAssemblyName(file).Name;
                    }
                    catch (Exception exception)
                    {
                        PortLog.Warning("Could not read " + Path.GetFileName(file) + " (" + exception.Message
                            + "): it is not loaded again until the next restart");
                        continue;
                    }

                    if (loaded.Contains(assemblyName))
                    {
                        // Loaded already: it runs as Carbon left it. Whether it then failed while
                        // starting cannot be told apart here, and a second copy must not run next to it.
                        PortLog.Info(Path.GetFileName(file) + " was loaded before FerritePort started:"
                            + " it runs without the fixes until the next start");
                        continue;
                    }

                    PortLog.Info(Path.GetFileName(file) + " was not loaded before FerritePort started: loading it again with the fixes");
                    manager.Load(file, "FerritePort");
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not load again the extensions that failed before FerritePort", exception);
            }
        }

        /// <summary>
        /// Once all plugins are loaded, at the start FerritePort was installed: the plugins that
        /// failed to compile before it started, whose sources it never saw, are compiled again.
        /// </summary>
        private static void RescueEarlierPlugins()
        {
            try
            {
                var failed = ModLoader.FailedCompilations;
                if (failed == null)
                {
                    return;
                }

                foreach (var pair in failed.ToArray())
                {
                    if (pair.Value.Errors == null || pair.Value.Errors.Count == 0)
                    {
                        continue;
                    }

                    var name = Path.GetFileName(pair.Key);
                    if (string.IsNullOrEmpty(name) || StatusBoard.Has(StatusBoard.Plugins, name)
                        || PortConfig.Current.IsIgnored(StatusBoard.Plugins, name))
                    {
                        continue;
                    }

                    PortLog.Info(name + " failed to compile before FerritePort started: compiling it again with the fixes");
                    ConsoleSystem.Run(ConsoleSystem.Option.Server.Quiet(), "c.reload", Path.GetFileNameWithoutExtension(name));
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not compile again the plugins that failed before FerritePort", exception);
            }
        }

        /// <summary>Follows the plugins Carbon loads and unloads, for the status.</summary>
        private static void WatchPlugins()
        {
            try
            {
                Services.Events.Subscribe(CarbonEvent.PluginLoaded, args =>
                {
                    var plugin = Payload(args);
                    if (plugin != null)
                    {
                        StatusBoard.PluginAdded(plugin.Name, plugin.FileName, plugin.Title);
                    }
                });
                Services.Events.Subscribe(CarbonEvent.PluginUnloaded, args =>
                {
                    var plugin = Payload(args);
                    // Carbon unloads every plugin when the server stops: the status keeps how each
                    // one did while the server ran.
                    if (plugin != null && _started && !Stopping)
                    {
                        StatusBoard.PluginRemoved(plugin.FileName);
                    }
                });
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not follow the plugins Carbon loads; fixes still apply", exception);
            }
        }

        /// <summary>The plugin an event of Carbon is about.</summary>
        /// <param name="args">The event's arguments.</param>
        /// <returns>The plugin, or null when the event carries none.</returns>
        private static Plugin Payload(EventArgs args)
        {
            var carbonArgs = args as CarbonEventArgs;
            return carbonArgs != null ? carbonArgs.Payload as Plugin : null;
        }

        /// <summary>
        /// Registers ferriteport.status for the server console and RCON, and for admins in their
        /// F1 console. A failure is logged: status.txt still says the same.
        /// </summary>
        private static void RegisterCommand()
        {
            try
            {
                string reason;
                Services.Commands.RegisterCommand(new Command.RCon
                {
                    Name = StatusCommand,
                    Help = "What FerritePort did to each plugin and extension",
                    Callback = Status
                }, out reason);
                Services.Commands.RegisterCommand(new Command.ClientConsole
                {
                    Name = StatusCommand,
                    Help = "What FerritePort did to each plugin and extension",
                    Callback = Status,
                    Auth = new Command.Authentication { AuthLevel = 2 }
                }, out reason);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not register the " + StatusCommand + " command; see data/FerritePort/status.txt", exception);
            }
        }

        /// <summary>Runs ferriteport.status: writes status.txt again and replies with its lines.</summary>
        /// <param name="args">The command's arguments, which carry the reply.</param>
        private static void Status(Command.Args args)
        {
            StatusBoard.Save();
            args.ReplyWith(string.Join("\n", StatusBoard.Lines()) + "\n\nWritten to " + StatusBoard.StatusFile);
        }
    }
}
