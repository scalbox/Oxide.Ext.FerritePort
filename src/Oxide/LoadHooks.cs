using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Oxide.Core.Extensions;
using Oxide.Core.Logging;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Where the fixes plug into Oxide. Oxide for Ferrite has its own hooks for this,
    /// Extension.FixAssembly and Extension.FixSource, but they are internal: only Oxide's own
    /// extensions can override them. So the two methods that call them are patched instead.
    ///
    /// ExtensionManager.FixAssembly hands an extension's bytes to every loaded extension, in load
    /// order, before Oxide loads it. Oxide.Ferrite comes first and runs Ferrite's official fixer
    /// (ModFix), which refuses what it cannot fix alone: the chain stops there. A prefix runs the
    /// fixes before the chain, as the converter runs them before ModFix; a postfix reads the
    /// chain's verdict (null: refused). ExtensionManager.LoadExtension, around it, says whether
    /// the extension was loaded in the end.
    ///
    /// CompilerService.ApplySourceFixer hands each plugin source to the same chain before Oxide
    /// compiles it. A postfix runs the fixes after it, on ModFix's result, as the converter does.
    ///
    /// Compilation.ResolveReferencePath tells the compiler which file to read for a reference: a
    /// postfix points it to the extension as it was loaded (LoadedCopies). CompoundLogger.Write
    /// gets a prefix while the extensions load, to drop one wrong warning of Oxide (SelfInstall).
    /// </summary>
    internal static class LoadHooks
    {
        /// <summary>The Harmony id of every patch made here, so that only these are removed.</summary>
        private const string HarmonyId = "scalbox.ferriteport";

        /// <summary>The Harmony instance of the patches; null before Install and after Uninstall.</summary>
        private static Harmony _harmony;

        /// <summary>
        /// CompilerService._preprocessor: the preprocessor symbols Oxide compiles plugins with, read
        /// in AfterSourceFixer. Null when this Oxide has no such field.
        /// </summary>
        private static FieldInfo _preprocessor;

        /// <summary>
        /// CompoundLogger.Write, patched while the extensions load to drop Oxide's warning about
        /// this DLL; null once the patch is removed, or when this Oxide has no such method.
        /// </summary>
        private static MethodInfo _logWrite;

        /// <summary>Patches what this Oxide has. Returns whether extensions are fixed.</summary>
        /// <returns>
        /// True when ExtensionManager.FixAssembly was patched, so extensions are fixed; false when
        /// this Oxide lacks it (plugins can still be fixed).
        /// </returns>
        public static bool Install()
        {
            _harmony = new Harmony(HarmonyId);

            _logWrite = AccessTools.Method(typeof(CompoundLogger), "Write", new[] { typeof(LogType), typeof(string), typeof(object[]) });
            if (_logWrite != null)
            {
                Patch(_logWrite, new HarmonyMethod(typeof(SelfInstall), nameof(SelfInstall.BeforeLogWrite)), null,
                    "CompoundLogger.Write: Oxide's warning about this DLL is not dropped");
            }

            var compilation = AccessTools.TypeByName("Oxide.Plugins.Compilation");
            var resolveReferencePath = compilation == null
                ? null
                : AccessTools.Method(compilation, "ResolveReferencePath", new[] { typeof(string) });
            Patch(resolveReferencePath, null, new HarmonyMethod(typeof(LoadHooks), nameof(AfterResolveReferencePath)),
                "Compilation.ResolveReferencePath: plugins compile against the original extension files");

            var compilablePlugin = AccessTools.TypeByName("Oxide.Plugins.CompilablePlugin");
            var addReference = compilation == null || compilablePlugin == null
                ? null
                : AccessTools.Method(compilation, "AddReference", new[] { compilablePlugin, typeof(string) });
            Patch(addReference, new HarmonyMethod(typeof(LoadHooks), nameof(BeforeAddReference)), null,
                "Compilation.AddReference: plugins that reference Unity.Mathematics or Unity.Burst are not compiled");

            var sourceFixer = AccessTools.TypeByName("Oxide.CSharp.CompilerService");
            var applySourceFixer = sourceFixer == null
                ? null
                : AccessTools.Method(sourceFixer, "ApplySourceFixer", new[] { typeof(string), typeof(byte[]), typeof(string[]) });
            if (applySourceFixer != null)
            {
                _preprocessor = AccessTools.Field(sourceFixer, "_preprocessor");
            }

            Patch(applySourceFixer, null, new HarmonyMethod(typeof(LoadHooks), nameof(AfterSourceFixer)),
                "CompilerService.ApplySourceFixer: plugins are not fixed");

            var fixAssembly = AccessTools.Method(typeof(ExtensionManager), "FixAssembly", new[] { typeof(string), typeof(byte[]) });
            if (!Patch(fixAssembly,
                new HarmonyMethod(typeof(LoadHooks), nameof(BeforeFixAssembly)),
                new HarmonyMethod(typeof(LoadHooks), nameof(AfterFixAssembly)),
                "ExtensionManager.FixAssembly: extensions are not fixed"))
            {
                return false;
            }

            // Around the whole load, to see whether the extension was loaded in the end.
            var loadExtension = AccessTools.Method(typeof(ExtensionManager), "LoadExtension", new[] { typeof(string) });
            Patch(loadExtension,
                new HarmonyMethod(typeof(LoadHooks), nameof(BeforeLoadExtension)),
                new HarmonyMethod(typeof(LoadHooks), nameof(AfterLoadExtension)),
                "ExtensionManager.LoadExtension: whether extensions are loaded is not recorded");

            return true;
        }

        /// <summary>
        /// Patches one method, or says in the log what is lost without it. Never throws: the other
        /// patches, and the load of this extension, go on.
        /// </summary>
        /// <param name="method">The method to patch; null when this Oxide lacks it.</param>
        /// <param name="prefix">The prefix, or null.</param>
        /// <param name="postfix">The postfix, or null.</param>
        /// <param name="missing">The method, and what is lost without the patch, for the log.</param>
        /// <returns>True when the method was patched.</returns>
        private static bool Patch(MethodInfo method, HarmonyMethod prefix, HarmonyMethod postfix, string missing)
        {
            if (method == null)
            {
                PortLog.Warning("This Oxide has no " + missing);
                return false;
            }

            try
            {
                _harmony.Patch(method, prefix, postfix);
                return true;
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not patch " + missing, exception);
                return false;
            }
        }

        /// <summary>
        /// The extensions are loaded: Oxide's warning about this one has been written, or not.
        /// </summary>
        public static void StopFilteringLog()
        {
            try
            {
                if (_harmony != null && _logWrite != null)
                {
                    _harmony.Unpatch(_logWrite, HarmonyPatchType.Prefix, HarmonyId);
                    _logWrite = null;
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not remove the log filter", exception);
            }
        }

        /// <summary>Removes every patch made here, when the server shuts down.</summary>
        public static void Uninstall()
        {
            if (_harmony != null)
            {
                _harmony.UnpatchAll(HarmonyId);
                _harmony = null;
            }
        }

        /// <summary>
        /// Prefix on ExtensionManager.FixAssembly: runs the extension fixes on the bytes before the
        /// chain of fixers, so ModFix gets the fixed assembly. On a failure the bytes go on as read.
        /// </summary>
        /// <remarks>
        /// Harmony matches the parameters by name: fileName and data, as in
        /// ExtensionManager.FixAssembly. __state keeps the bytes read from the file, for the postfix.
        /// </remarks>
        /// <param name="fileName">The extension's file, as Oxide passes it to FixAssembly.</param>
        /// <param name="data">
        /// The bytes read from the file; replaced by the fixed bytes, which the chain then gets.
        /// </param>
        /// <param name="__state">
        /// Set by Harmony's convention to the bytes read from the file, handed to
        /// <see cref="AfterFixAssembly"/>.
        /// </param>
        private static void BeforeFixAssembly(string fileName, ref byte[] data, out byte[] __state)
        {
            __state = data;
            try
            {
                data = AssemblyFixes.Fix(fileName, data);
            }
            catch (Exception exception)
            {
                // The original bytes go on to ModFix: a failure here must not stop the load.
                PortLog.Error("Could not fix " + Path.GetFileName(fileName) + ", passed on as it is", exception);
                StatusBoard.FixerFailed(StatusBoard.Extensions, Path.GetFileName(fileName), exception);
            }
        }

        /// <summary>
        /// Postfix on ExtensionManager.FixAssembly: records ModFix's verdict, renames what the
        /// rescue needs (<see cref="ExtensionRescue"/>), then keeps the loaded copy for the compiler
        /// (<see cref="LoadedCopies"/>). Extensions left alone in the config are not recorded.
        /// </summary>
        /// <remarks>
        /// Harmony matches fileName by name, as in ExtensionManager.FixAssembly.
        /// </remarks>
        /// <param name="fileName">The extension's file, as Oxide passes it to FixAssembly.</param>
        /// <param name="__result">
        /// What the chain returned: null when Ferrite's fixer (ModFix) refused it. Replaced by the
        /// renamed bytes when the rescue changes them; Oxide then loads it.
        /// </param>
        /// <param name="__state">
        /// The bytes read from the file, before any fix, set by <see cref="BeforeFixAssembly"/>.
        /// </param>
        private static void AfterFixAssembly(string fileName, ref byte[] __result, byte[] __state)
        {
            try
            {
                if (AssemblyFixes.IsLeftAlone(fileName))
                {
                    return;
                }

                StatusBoard.FerriteFixerVerdict(Path.GetFileName(fileName), __result != null,
                    LogWatch.Captured() ?? "no reason in the log");
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not record the result of " + Path.GetFileName(fileName), exception);
            }

            if (__result == null)
            {
                return;
            }

            try
            {
                // After ModFix, which resolves references by their original names.
                __result = ExtensionRescue.Apply(fileName, __result);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not rename the references of " + Path.GetFileName(fileName) + ", loaded as it is", exception);
            }

            try
            {
                LoadedCopies.Store(fileName, __state, __result);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not keep " + Path.GetFileName(fileName) + " for the compiler", exception);
            }
        }

        /// <summary>
        /// Postfix on Compilation.ResolveReferencePath: points the compiler to the copy of the
        /// extension as it was loaded, when there is one. On a failure the original file is used.
        /// </summary>
        /// <remarks>
        /// The parameter is fileName in Oxide; __0, matched by position, does not depend on it.
        /// </remarks>
        /// <param name="__0">The first parameter of ResolveReferencePath: the reference to find.</param>
        /// <param name="__result">
        /// The file Oxide found for the reference; replaced by the loaded copy when there is one.
        /// </param>
        private static void AfterResolveReferencePath(string __0, ref string __result)
        {
            try
            {
                var copy = LoadedCopies.Resolve(__0);
                if (copy != null)
                {
                    __result = copy;
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not resolve " + __0 + " for the compiler, the original is used", exception);
            }
        }

        /// <summary>
        /// Harmony prefix on Compilation.AddReference(CompilablePlugin, string): the name of a
        /// '// Reference:' line, replaced when it is a Unity assembly Ferrite lacks
        /// (<see cref="ReferenceFixes"/>).
        /// </summary>
        /// <param name="__0">
        /// Harmony passes the first argument of AddReference: the CompilablePlugin whose line is read,
        /// taken as object because the type is internal. Only its Name is read, for the log.
        /// </param>
        /// <param name="__1">
        /// Harmony passes the second argument by reference: the assembly name of the '// Reference:'
        /// line. Rewritten to the Ferrite assembly when one replaces it; AddReference then goes on
        /// with the new name. Left as it is otherwise.
        /// </param>
        private static void BeforeAddReference(object __0, ref string __1)
        {
            try
            {
                var field = __0 == null ? null : __0.GetType().GetField("Name", BindingFlags.Public | BindingFlags.Instance);
                var name = field != null ? field.GetValue(__0) as string : null;
                var replacement = ReferenceFixes.Replacement(name == null ? null : name + ".cs", __1);
                if (replacement != null)
                {
                    __1 = replacement;
                }
            }
            catch (Exception exception)
            {
                // Oxide goes on with the name as it was.
                PortLog.Error("Could not check the reference " + __1, exception);
            }
        }

        /// <summary>
        /// Prefix on ExtensionManager.LoadExtension: skips an extension in Oxide's own folder that
        /// belongs in oxide/extensions (see StrayExtensions), where it is moved and loaded from;
        /// otherwise starts reading the log, to catch the reason ModFix or Oxide gives if the
        /// extension is not loaded.
        /// </summary>
        /// <remarks>Harmony matches filename by name, as in ExtensionManager.LoadExtension.</remarks>
        /// <param name="filename">The extension's file, as Oxide passes it to LoadExtension.</param>
        /// <returns>False to skip the load of a moved file; true, also on any failure, to load it.</returns>
        private static bool BeforeLoadExtension(string filename)
        {
            if (StrayExtensions.ShouldSkip(filename))
            {
                return false;
            }

            LogWatch.BeginCapture();
            return true;
        }

        /// <summary>
        /// Postfix on ExtensionManager.LoadExtension: records on the status board whether the
        /// extension was loaded in the end, with the reason read from the log when it was not, and
        /// stops reading the log.
        /// </summary>
        /// <remarks>Harmony matches filename by name, as in ExtensionManager.LoadExtension.</remarks>
        /// <param name="__instance">
        /// The ExtensionManager that ran the load; its extensions are searched for this file.
        /// </param>
        /// <param name="filename">The extension's file, as Oxide passes it to LoadExtension.</param>
        private static void AfterLoadExtension(ExtensionManager __instance, string filename)
        {
            try
            {
                if (filename == null || AssemblyFixes.IsLeftAlone(filename) || StrayExtensions.ShouldSkip(filename))
                {
                    return;
                }

                var full = Path.GetFullPath(filename);
                var loaded = __instance.GetAllExtensions().Any(e => e.Filename != null
                    && string.Equals(Path.GetFullPath(e.Filename), full, StringComparison.OrdinalIgnoreCase));
                var name = Path.GetFileName(filename);
                if (loaded)
                {
                    StatusBoard.Loaded(StatusBoard.Extensions, name);
                }
                else
                {
                    StatusBoard.Failed(StatusBoard.Extensions, name, "not loaded: " + (LogWatch.Captured() ?? "no reason in the log"));
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not record the result of " + Path.GetFileName(filename), exception);
            }
            finally
            {
                LogWatch.EndCapture();
            }
        }

        /// <summary>
        /// Postfix on CompilerService.ApplySourceFixer: runs the plugin fixes on ModFix's result, with
        /// the compiler's preprocessor symbols. On a failure Oxide compiles what ModFix returned.
        /// </summary>
        /// <remarks>
        /// Harmony matches name and paths by name, as in CompilerService.ApplySourceFixer.
        /// </remarks>
        /// <param name="__instance">
        /// The CompilerService, typed as object because the type is internal; its _preprocessor
        /// field gives the symbols.
        /// </param>
        /// <param name="name">The plugin's file name.</param>
        /// <param name="paths">The references of the compilation, as paths.</param>
        /// <param name="__result">
        /// What ApplySourceFixer returns: the source after ModFix; replaced by the fixed source.
        /// </param>
        private static void AfterSourceFixer(object __instance, string name, string[] paths, ref byte[] __result)
        {
            try
            {
                var symbols = _preprocessor != null ? _preprocessor.GetValue(__instance) as string[] : null;
                __result = PluginFixes.Instance.Fix(name, __result, symbols, paths);
            }
            catch (Exception exception)
            {
                // Oxide compiles what ModFix returned.
                PortLog.Error("Could not fix " + name + ", it is compiled as it is", exception);
            }
        }
    }
}
