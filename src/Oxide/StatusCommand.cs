using System;
using System.Collections.Generic;
using System.Linq;
using Oxide.Core;
using Oxide.Core.Libraries.Covalence;
using Oxide.Core.Plugins;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Gives Oxide the plugin below as a core plugin: commands belong to plugins, and core
    /// plugins are loaded once Covalence, which registers them, is ready.
    /// </summary>
    public sealed class FerritePortPluginLoader : PluginLoader
    {
        /// <summary>The core plugins Oxide creates: only <see cref="FerritePortCommands"/>.</summary>
        public override Type[] CorePlugins
        {
            get { return new[] { typeof(FerritePortCommands) }; }
        }

        /// <summary>No plugin files of its own to look for in oxide/plugins.</summary>
        /// <param name="directory">The folder Oxide scans for plugin files.</param>
        /// <returns>Always empty.</returns>
        public override IEnumerable<string> ScanDirectory(string directory)
        {
            return Enumerable.Empty<string>();
        }
    }

    /// <summary>
    /// The ferriteport.status command, for the server console, RCON and admins: what
    /// oxide/data/FerritePort/status.txt says, without opening it.
    /// </summary>
    public sealed class FerritePortCommands : Plugin
    {
        /// <summary>The command's name, as typed in the console or chat.</summary>
        public const string StatusCommand = "ferriteport.status";

        /// <summary>Names the plugin FerritePort, with the extension's version.</summary>
        public FerritePortCommands()
        {
            Name = "FerritePort";
            Title = "FerritePort";
            Author = "Scalbox";
            var version = typeof(FerritePortCommands).Assembly.GetName().Version;
            Version = new VersionNumber(version.Major, version.Minor, version.Build);
        }

        /// <summary>
        /// Called by Oxide when the plugin joins the plugin manager: declares the status command,
        /// then lets Oxide register it. AddCovalenceCommand only adds the command to the plugin's
        /// list, and the base method hands that list to Covalence: declared after it, the command
        /// would never reach the console. A failure is logged and the plugin stays loaded
        /// without it.
        /// </summary>
        /// <param name="manager">The plugin manager the plugin is added to.</param>
        public override void HandleAddedToManager(PluginManager manager)
        {
            try
            {
                AddCovalenceCommand(new[] { StatusCommand }, new string[0], Status);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not declare the " + StatusCommand + " command; see data/FerritePort/status.txt", exception);
            }

            try
            {
                base.HandleAddedToManager(manager);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not register the " + StatusCommand + " command; see data/FerritePort/status.txt", exception);
            }
        }

        /// <summary>The plugin handles no hook: the command is called through Covalence.</summary>
        /// <param name="hook">The name of the hook Oxide calls.</param>
        /// <param name="args">The hook's arguments.</param>
        /// <returns>Always null: no hook result.</returns>
        protected override object OnCallHook(string hook, object[] args)
        {
            return null;
        }

        /// <summary>
        /// Runs ferriteport.status: writes status.txt again and replies with its lines and where
        /// it is. Players who are not admins get a refusal.
        /// </summary>
        /// <param name="caller">Who typed the command: the server console, RCON or a player.</param>
        /// <param name="command">The command as typed.</param>
        /// <param name="args">The command's arguments, unused.</param>
        /// <returns>Always true: the command was handled.</returns>
        private bool Status(IPlayer caller, string command, string[] args)
        {
            if (!caller.IsServer && !caller.IsAdmin)
            {
                caller.Reply("This command is for the server console and admins.");
                return true;
            }

            StatusBoard.Save();
            caller.Reply(string.Join("\n", StatusBoard.Lines()) + "\n\nWritten to " + StatusBoard.StatusFile);
            return true;
        }
    }
}
