using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The libraries an extension built for Oxide registers, kept on Carbon. On Oxide an
    /// extension registers its libraries with Manager.RegisterLibrary(name, library), and its
    /// plugins get them back with GetLibrary&lt;T&gt;(). Carbon's conversion drops those calls,
    /// so GetLibrary&lt;T&gt;() makes an empty instance without running its constructor, and the
    /// plugins fail on it ("Object reference not set to an instance of an object" in
    /// DiscordCommand, DiscordPlaceholders, ...).
    ///
    /// The engine makes these calls work on Carbon in every extension it fixes, with a helper
    /// written into the extension. This class does the same for those the engine could not fix
    /// (a reference that does not resolve), which go on to Carbon as they are: before Carbon
    /// converts the extension, each such call is turned into a call to <see cref="Register"/>,
    /// which puts the library where Carbon's GetLibrary looks first, under the same name.
    /// </summary>
    public static class CarbonLibraries
    {
        /// <summary>The library cache of Carbon's Oxide package: OxideMod._libraryCache.</summary>
        private static ConcurrentDictionary<string, object> _cache;

        /// <summary>
        /// Called by the converted extensions in place of ExtensionManager.RegisterLibrary: keeps
        /// the library under its name, replacing an empty one made before. Never throws.
        /// </summary>
        /// <param name="manager">The extension manager the extension called, unused.</param>
        /// <param name="name">The library's name, as the extension gave it.</param>
        /// <param name="library">The library.</param>
        public static void Register(object manager, string name, object library)
        {
            try
            {
                if (string.IsNullOrEmpty(name) || library == null)
                {
                    return;
                }

                var cache = Cache();
                if (cache == null)
                {
                    PortLog.Warning("Carbon has no library cache: " + name + " is not registered, plugins that use it may fail");
                    return;
                }

                cache[name] = library;
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not register the library " + name, exception);
            }
        }

        /// <summary>OxideMod._libraryCache of Carbon's Oxide package, found once.</summary>
        /// <returns>The cache, or null when this Carbon has none.</returns>
        private static ConcurrentDictionary<string, object> Cache()
        {
            if (_cache == null)
            {
                var oxideMod = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(a => a.GetName().Name == "Carbon.Oxide")
                    .Select(a => a.GetType("Oxide.Core.OxideMod"))
                    .FirstOrDefault(t => t != null);
                var field = oxideMod != null
                    ? oxideMod.GetField("_libraryCache", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                    : null;
                _cache = field != null ? field.GetValue(null) as ConcurrentDictionary<string, object> : null;
            }

            return _cache;
        }

        /// <summary>
        /// Turns the extension's calls of ExtensionManager.RegisterLibrary(string, Library) into
        /// calls of <see cref="Register"/>. Done before Carbon's conversion, which would drop
        /// them. Never throws.
        /// </summary>
        /// <param name="name">The extension's file name, for the log.</param>
        /// <param name="raw">The extension, as built for Oxide (and fixed for Ferrite).</param>
        /// <returns>The changed bytes, or null when it makes no such call or a failure occurred.</returns>
        internal static byte[] Redirect(string name, byte[] raw)
        {
            try
            {
                using (var resolver = CarbonCompatFixes.NewResolver())
                using (var module = ModuleDefinition.ReadModule(new MemoryStream(raw),
                           new ReaderParameters { AssemblyResolver = resolver, InMemory = true }))
                {
                    MethodReference register = null;
                    var changed = 0;
                    foreach (var type in module.GetTypes())
                    {
                        foreach (var method in type.Methods.Where(m => m.HasBody))
                        {
                            foreach (var instruction in method.Body.Instructions)
                            {
                                var called = instruction.Operand as MethodReference;
                                if ((instruction.OpCode != OpCodes.Callvirt && instruction.OpCode != OpCodes.Call) || called == null
                                    || called.Name != "RegisterLibrary" || called.Parameters.Count != 2 || !called.HasThis
                                    || called.DeclaringType.FullName != "Oxide.Core.Extensions.ExtensionManager")
                                {
                                    continue;
                                }

                                register = register ?? module.ImportReference(typeof(CarbonLibraries).GetMethod(nameof(Register)));
                                instruction.OpCode = OpCodes.Call;
                                instruction.Operand = register;
                                changed++;
                            }
                        }
                    }

                    if (changed == 0)
                    {
                        return null;
                    }

                    using (var output = new MemoryStream())
                    {
                        module.Write(output);
                        PortLog.Info(name + ": " + changed + " libraries registered with Carbon, which would drop them");
                        return output.ToArray();
                    }
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not keep the libraries of " + name + " for Carbon", exception);
                return null;
            }
        }
    }
}
