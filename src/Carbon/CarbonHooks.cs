using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Carbon.Jobs;
using Carbon.Managers;
using HarmonyLib;
using Mono.Cecil;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Where the fixes plug into Carbon for Ferrite.
    ///
    /// Carbon loads an extension of carbon/extensions in three steps: ExtensionManager.Load reads
    /// it with Mono.Cecil and writes it again, AssemblyManager.Convert hands it to the converters
    /// (Carbon's Oxide package turns Oxide's types into Carbon's), and AssemblyContexts.Fix hands
    /// it to Ferrite's official fixer, ModFix, which refuses what it cannot fix alone. The
    /// extension fixes run first among the converters (<see cref="ExtensionConverter"/>), on the
    /// extension as built for Oxide, as the converter does before ModFix. A postfix on
    /// AssemblyContexts.Fix reads ModFix's verdict, and one on ExtensionManager.Load whether the
    /// extension was loaded in the end. ExtensionManager's resolver does not look in .NET's own
    /// folder, which its first step may need: a postfix lets it.
    ///
    /// Carbon compiles a plugin in ScriptCompilationThread: FerriteCompilation.Fix runs ModFix on
    /// each source, then Carbon translates Oxide's names into its own. A postfix on
    /// FerriteCompilation.Fix runs the plugin fixes on ModFix's result, before the translation,
    /// as the converter does. A prefix on ScriptCompilationThread.Start replaces the
    /// '// Reference:' lines that name a Unity assembly Ferrite lacks (ReferenceFixes).
    /// </summary>
    internal static class CarbonHooks
    {
        /// <summary>The Harmony id of every patch made here, so that only these are removed.</summary>
        private const string HarmonyId = "scalbox.ferriteport";

        /// <summary>The Harmony instance of the patches; null before Install and after Uninstall.</summary>
        private static Harmony _harmony;

        /// <summary>The converter added to Carbon's, removed again at shutdown.</summary>
        private static ExtensionConverter _converter;

        /// <summary>
        /// Adds the converter and patches what this Carbon has; what it lacks is said in the log.
        /// </summary>
        public static void Install()
        {
            _converter = new ExtensionConverter();
            // First: the fixes are made on the extension as built for Oxide, before Carbon's
            // Oxide package converts it.
            Services.Assemblies.Converters.Insert(0, _converter);

            _harmony = new Harmony(HarmonyId);

            Patch(Find(typeof(AssemblyManager), "Convert", typeof(string), typeof(AddonType), typeof(byte[]).MakeByRefType()),
                null, nameof(AfterConverters), null, "AssemblyManager.Convert: what Carbon's conversion leaves undone is not finished");

            Patch(Find(typeof(AssemblyContexts), "Fix", typeof(string), typeof(byte[])),
                null, nameof(AfterFerriteFixer), null, "AssemblyContexts.Fix: the verdict of Ferrite's fixer is not recorded");

            Patch(Find(typeof(ExtensionManager), "Load", typeof(string), typeof(string)),
                nameof(BeforeLoadExtension), null, nameof(AfterLoadExtension),
                "ExtensionManager.Load: whether extensions are loaded is not recorded");

            Patch(Find(typeof(ExtensionManager.Resolver), "Resolve", typeof(AssemblyNameReference)),
                null, nameof(AfterResolve), null, "ExtensionManager.Resolver: extensions with .NET enum defaults may not load");

            Patch(Find(typeof(FerriteCompilation), "Fix", typeof(string), typeof(string), typeof(IEnumerable<string>), typeof(string)),
                null, nameof(AfterSourceFixer), null, "FerriteCompilation.Fix: plugins are not fixed");

            Patch(Find(typeof(ScriptCompilationThread), "Start"),
                nameof(BeforeCompilation), null, null,
                "ScriptCompilationThread.Start: plugins that reference Unity.Mathematics or Unity.Burst are compiled without it");
        }

        /// <summary>
        /// A method of Carbon by its name and first parameters. Carbon's Ferrite build changes
        /// often and adds parameters at the end (FerriteCompilation.Fix got a fifth one, isQuiet):
        /// the hooks read only the parameters named here, so such a method is still the right one.
        /// </summary>
        /// <param name="type">The class that declares the method.</param>
        /// <param name="name">The method's name.</param>
        /// <param name="parameters">The types of its first parameters.</param>
        /// <returns>
        /// The method with exactly these parameters, otherwise the one with the fewest more; null
        /// when there is none.
        /// </returns>
        private static MethodInfo Find(Type type, string name, params Type[] parameters)
        {
            return AccessTools.GetDeclaredMethods(type)
                .Where(m => m.Name == name && !m.IsGenericMethodDefinition)
                .Select(m => new { Method = m, Types = m.GetParameters().Select(p => p.ParameterType).ToArray() })
                .Where(m => m.Types.Length >= parameters.Length && m.Types.Take(parameters.Length).SequenceEqual(parameters))
                .OrderBy(m => m.Types.Length)
                .Select(m => m.Method)
                .FirstOrDefault();
        }

        /// <summary>Removes the converter and every patch made here, when the server shuts down.</summary>
        public static void Uninstall()
        {
            try
            {
                if (_converter != null)
                {
                    Services.Assemblies.Converters.Remove(_converter);
                    _converter = null;
                }
            }
            catch (Exception)
            {
                // The server is stopping: nothing loads any more.
            }

            if (_harmony != null)
            {
                _harmony.UnpatchAll(HarmonyId);
                _harmony = null;
            }
        }

        /// <summary>Patches one method, or says in the log what is lost without it.</summary>
        /// <param name="method">The method to patch; null when this Carbon lacks it.</param>
        /// <param name="prefix">The name of the prefix in this class, or null.</param>
        /// <param name="postfix">The name of the postfix in this class, or null.</param>
        /// <param name="finalizer">The name of the finalizer in this class, or null.</param>
        /// <param name="missing">What is lost without the patch, for the log.</param>
        private static void Patch(MethodInfo method, string prefix, string postfix, string finalizer, string missing)
        {
            if (method == null)
            {
                PortLog.Warning("This Carbon has no " + missing);
                return;
            }

            try
            {
                _harmony.Patch(method,
                    prefix: prefix == null ? null : new HarmonyMethod(typeof(CarbonHooks), prefix),
                    postfix: postfix == null ? null : new HarmonyMethod(typeof(CarbonHooks), postfix),
                    finalizer: finalizer == null ? null : new HarmonyMethod(typeof(CarbonHooks), finalizer));
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not patch " + missing, exception);
            }
        }

        /// <summary>
        /// Runs the extension fixes on each extension Carbon loads, first among its converters.
        /// </summary>
        private sealed class ExtensionConverter : AssemblyConverter
        {
            /// <summary>The name Carbon shows for this converter.</summary>
            public override string Name
            {
                get { return "FerritePort"; }
            }

            /// <summary>Only the extensions of carbon/extensions.</summary>
            /// <param name="type">The kind of assembly Carbon is loading.</param>
            /// <returns>True for extensions.</returns>
            public override bool Handles(AddonType type)
            {
                return type == AddonType.Extension;
            }

            /// <summary>
            /// Fixes the extension, or passes it on as it is. Never fails the load: a failure here
            /// leaves Carbon to do what it would have done.
            /// </summary>
            /// <param name="file">The extension's file name, as Carbon passes it.</param>
            /// <param name="type">The kind of assembly, an extension.</param>
            /// <param name="raw">The bytes read from the file; replaced by the fixed bytes.</param>
            /// <returns>Success when the bytes were changed, Skip otherwise.</returns>
            public override ConversionResult Convert(string file, AddonType type, ref byte[] raw)
            {
                try
                {
                    var path = Path.Combine(ServerPaths.UserExtensions, Path.GetFileName(file));
                    var fixedData = AssemblyFixes.Fix(path, raw) ?? raw;
                    if (!AssemblyFixes.IsLeftAlone(path))
                    {
                        // The libraries it registers, which Carbon's conversion would drop: the
                        // engine has done it already, unless it could not fix the extension.
                        fixedData = CarbonLibraries.Redirect(Path.GetFileName(file), fixedData) ?? fixedData;
                    }

                    if (ReferenceEquals(fixedData, raw))
                    {
                        return ConversionResult.Skip;
                    }

                    raw = fixedData;
                    return ConversionResult.Success;
                }
                catch (Exception exception)
                {
                    PortLog.Error("Could not fix " + file + ", passed on as it is", exception);
                    StatusBoard.FixerFailed(StatusBoard.Extensions, Path.GetFileName(file), exception);
                    return ConversionResult.Skip;
                }
            }
        }

        /// <summary>
        /// Postfix on AssemblyManager.Convert, once every converter has run (Carbon's Oxide package
        /// among them): finishes what Carbon's conversion of an extension leaves undone
        /// (<see cref="CarbonCompatFixes"/>). On a failure Carbon loads what its converters made.
        /// </summary>
        /// <remarks>Harmony matches file, type and raw by name, as in AssemblyManager.Convert.</remarks>
        /// <param name="file">The assembly's file name, as Carbon passes it.</param>
        /// <param name="type">The kind of assembly: only extensions are looked at.</param>
        /// <param name="raw">The converted bytes; replaced when something is finished.</param>
        /// <param name="__result">False when a converter refused the assembly: then nothing is done.</param>
        private static void AfterConverters(string file, AddonType type, ref byte[] raw, bool __result)
        {
            try
            {
                if (!__result || raw == null || type != AddonType.Extension || AssemblyFixes.IsLeftAlone(file))
                {
                    return;
                }

                var finished = CarbonCompatFixes.Apply(Path.GetFileName(file), raw);
                if (finished != null)
                {
                    raw = finished;
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not finish Carbon's conversion of " + file, exception);
            }
        }

        /// <summary>
        /// Postfix on AssemblyContexts.Fix: records ModFix's verdict on an extension of
        /// carbon/extensions. Carbon also passes other assemblies through it: those are skipped.
        /// </summary>
        /// <remarks>Harmony matches file by name, as in AssemblyContexts.Fix.</remarks>
        /// <param name="file">The assembly's file, as Carbon passes it.</param>
        /// <param name="__result">What ModFix returned: null when it refused the assembly.</param>
        private static void AfterFerriteFixer(string file, byte[] __result)
        {
            try
            {
                if (!IsUserExtension(file) || AssemblyFixes.IsLeftAlone(file))
                {
                    return;
                }

                StatusBoard.FerriteFixerVerdict(Path.GetFileName(file), __result != null,
                    CarbonLogWatch.Captured() ?? "no reason in the log");
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not record the result of " + Path.GetFileName(file), exception);
            }
        }

        /// <summary>
        /// Prefix on ExtensionManager.Load: starts reading the log, to catch the reason ModFix or
        /// Carbon gives if the extension is not loaded.
        /// </summary>
        private static void BeforeLoadExtension()
        {
            CarbonLogWatch.BeginCapture();
        }

        /// <summary>
        /// Finalizer on ExtensionManager.Load: records whether the extension was loaded, with the
        /// reason read from the log or the exception when it was not, and stops reading the log.
        /// The exception, if any, is thrown on as Carbon would have it.
        /// </summary>
        /// <remarks>Harmony matches file by name, as in ExtensionManager.Load.</remarks>
        /// <param name="file">The extension's file.</param>
        /// <param name="__result">The loaded assembly, or null when it was not loaded.</param>
        /// <param name="__exception">The exception Load threw, or null.</param>
        /// <returns><paramref name="__exception"/>, so that Harmony throws it on.</returns>
        private static Exception AfterLoadExtension(string file, Assembly __result, Exception __exception)
        {
            try
            {
                if (file != null && !AssemblyFixes.IsLeftAlone(file))
                {
                    var name = Path.GetFileName(file);
                    if (__result != null && __exception == null)
                    {
                        StatusBoard.Loaded(StatusBoard.Extensions, name);
                    }
                    else
                    {
                        var reason = CarbonLogWatch.Captured()
                            ?? (__exception != null ? __exception.GetType().Name + ": " + __exception.Message : "no reason in the log");
                        StatusBoard.Failed(StatusBoard.Extensions, name, "not loaded: " + reason);
                    }
                }
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not record the result of " + Path.GetFileName(file), exception);
            }
            finally
            {
                CarbonLogWatch.EndCapture();
            }

            return __exception;
        }

        /// <summary>
        /// Postfix on ExtensionManager.Resolver.Resolve: an assembly Carbon's resolver does not
        /// find is looked for in .NET's own folder. Writing an extension whose parameter has a
        /// .NET enum as default value needs the enum's definition ("Failed to resolve
        /// System.StringComparison"), and Carbon writes every extension before loading it.
        /// </summary>
        /// <param name="name">The assembly Carbon looked for.</param>
        /// <param name="__result">What Carbon found; set from .NET's folder when it found nothing.</param>
        private static void AfterResolve(AssemblyNameReference name, ref AssemblyDefinition __result)
        {
            try
            {
                if (__result != null || name == null)
                {
                    return;
                }

                var file = Path.Combine(ServerPaths.RuntimeDir, name.Name + ".dll");
                if (File.Exists(file))
                {
                    __result = AssemblyDefinition.ReadAssembly(file, new ReaderParameters { InMemory = true });
                }
            }
            catch (Exception)
            {
                // Carbon goes on with what it found, as without the patch.
            }
        }

        /// <summary>
        /// Postfix on FerriteCompilation.Fix: runs the plugin fixes on ModFix's result. On a
        /// failure Carbon compiles what ModFix returned.
        /// </summary>
        /// <remarks>Harmony matches fileName and pluginName by name, as in FerriteCompilation.Fix.</remarks>
        /// <param name="fileName">The source file's name.</param>
        /// <param name="pluginName">The plugin's file name, for the log.</param>
        /// <param name="__result">The source after ModFix; replaced by the fixed source.</param>
        private static void AfterSourceFixer(string fileName, string pluginName, ref string __result)
        {
            try
            {
                var references = CarbonPlugins.References();
                if (references == null)
                {
                    return;
                }

                var name = Path.GetFileName(fileName ?? pluginName);
                if (string.IsNullOrEmpty(name))
                {
                    return;
                }

                if (!name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    name += ".cs";
                }

                __result = PluginFixes.Instance.FixText(name, __result, CarbonPlugins.OxideDefines, references);
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not fix " + (pluginName ?? fileName) + ", it is compiled as it is", exception);
            }
        }

        /// <summary>
        /// Prefix on ScriptCompilationThread.Start, before Carbon looks for the references of the
        /// '// Reference:' lines, which it read before any source fixer ran:
        ///   - the names that are Unity assemblies Ferrite lacks are replaced with the Ferrite ones;
        ///   - JetBrains.Annotations is added when a source uses it and this Carbon does not give it
        ///     to every plugin. Oxide and Carbon's current build do, earlier builds of Carbon gave
        ///     it only to those that asked. The plugin fixer adds the line to the source, as the
        ///     converter does, but on the server Carbon has read the lines already.
        /// </summary>
        /// <param name="__instance">The compilation about to start.</param>
        private static void BeforeCompilation(ScriptCompilationThread __instance)
        {
            try
            {
                var source = __instance.InitialSource;
                var plugin = source != null ? source.ContextFileName : null;
                if (plugin != null && PortConfig.Current.IsIgnored(StatusBoard.Plugins, plugin))
                {
                    return;
                }

                var references = (__instance.References ?? new string[0])
                    .Select(r => ReferenceFixes.Replacement(plugin, r) ?? r)
                    .ToList();

                var sources = __instance.Sources;
                if (!references.Contains(JetBrainsAnnotations, StringComparer.OrdinalIgnoreCase) && sources != null
                    && sources.Any(s => s != null && s.Content != null && JetBrainsUse.IsMatch(s.Content))
                    && !GivenToEveryPlugin(JetBrainsAnnotations))
                {
                    references.Add(JetBrainsAnnotations);
                    PortLog.Info((plugin ?? "a plugin") + ": uses JetBrains.Annotations, which this Carbon gives only to the plugins"
                        + " that reference it: referenced");
                }

                __instance.References = references.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not check the references of a plugin", exception);
            }
        }

        /// <summary>Whether Carbon references an assembly in every plugin (AssemblyManager.RefWhitelist).</summary>
        /// <param name="assembly">The assembly's name, without .dll.</param>
        /// <returns>True when it is in the list; false when it is not, or this Carbon has no such list.</returns>
        private static bool GivenToEveryPlugin(string assembly)
        {
            var property = AccessTools.Property(typeof(AssemblyManager), "RefWhitelist");
            var names = property != null ? property.GetValue(Services.Assemblies) as IEnumerable<string> : null;
            return names != null && names.Contains(assembly, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>The assembly of JetBrains' attributes, in carbon/managed/lib.</summary>
        private const string JetBrainsAnnotations = "JetBrains.Annotations";

        /// <summary>A source that names the JetBrains.Annotations namespace, in a using or a qualified name.</summary>
        private static readonly System.Text.RegularExpressions.Regex JetBrainsUse =
            new System.Text.RegularExpressions.Regex(@"\bJetBrains\s*\.\s*Annotations\b");

        /// <summary>Whether a file is in carbon/extensions.</summary>
        /// <param name="file">The file's path, or null.</param>
        /// <returns>True when its folder is carbon/extensions.</returns>
        private static bool IsUserExtension(string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return false;
            }

            var folder = Path.GetDirectoryName(Path.GetFullPath(file));
            return string.Equals(folder?.TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(ServerPaths.UserExtensions).TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
