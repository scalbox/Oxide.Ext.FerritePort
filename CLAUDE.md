# CLAUDE.md

Guidance for Claude Code when working in this repository.

## Language

- Talk to the user in **Italian**, with proper accented characters (`è`, `più`, `perché`).
- Everything in the repository is in **English**: code comments, runtime messages (log lines,
  error messages, `status.txt`, reports, command output), README,
  workflow files, commit messages. The one exception is `README.it.md`, the Italian translation
  of `README.md`, written with proper accented characters.

## What this project is

An extension for Oxide and Carbon that ports plugins (`.cs`) and extensions (`Oxide.Ext.*.dll`)
written for Unity-based Rust to Ferrite, the .NET 11 engine of the Rust dedicated server, while
the server loads them. It applies the fixes of rust-ferrite-port (the PowerShell converters),
compiling the same engines from a git submodule. `README.md` is the user documentation,
`README.it.md` its Italian translation.

The same sources build two DLLs, because each framework calls GetTypes on the whole DLL it loads
and one DLL citing both would load on neither: `ModFramework=Oxide` (default) builds
`Oxide.Ext.FerritePort.dll` with the `OXIDE` symbol, `ModFramework=Carbon` builds
`Carbon.Ext.FerritePort.dll` with `CARBON`. `src/*.cs` go into both, `src/Oxide/**` only into
the Oxide DLL, `src/Carbon/**` only into the Carbon DLL; framework-specific lines in shared files
sit under `#if CARBON` / `#else`. Both must behave exactly like the converter scripts: any
difference in a fix is a bug.

| File | Role |
|---|---|
| `Oxide.Ext.FerritePort.csproj` | the project. `ModFramework` picks the DLL (AssemblyName, symbols, sources, references; `obj/<Configuration>/<ModFramework>/`). The two file names are fixed and must never change: the installed copy and a new one put among the extensions must be the same extension to the framework |
| `src/PortInfo.cs` | the DLL's framework (`Oxide`/`Carbon`), its version (from the assembly) and the engines' version (written by the build) |
| `src/Oxide/FerritePortExtension.cs` | the Oxide `Extension`: name, version (from the assembly), load, rescue of the extensions that failed before it loaded, self-install |
| `src/Oxide/LoadHooks.cs` | Harmony patches: prefix on `ExtensionManager.FixAssembly` (extensions, before ModFix) and postfix (ModFix's verdict: null is refused; then the rescue renames, then the loaded copy is kept), prefix/postfix on `ExtensionManager.LoadExtension` (loaded or not), postfix on `CompilerService.ApplySourceFixer` (plugins, after ModFix), postfix on `Compilation.ResolveReferencePath` (the compiler reads the loaded copies), prefix on `Compilation.AddReference(plugin, name)` (`ReferenceFixes`: a `// Reference: Unity.X` Ferrite lacks becomes the Ferrite assembly, by the engine's public `FerritePluginFixer.FerriteReferenceFor`, because Oxide reads these lines in `PreparseScript`, before any source fixer), prefix on `CompoundLogger.Write` until `OnModLoad` (drops Oxide's "move it to oxide/extensions" warning about this DLL). `Extension.FixAssembly`/`FixSource` are internal in Oxide for Ferrite, so they cannot be overridden |
| `src/Oxide/SelfInstall.cs` | Oxide has no load order: it loads extensions in its own folder (that of `Oxide.Core.dll`, `oxide/.oxide` on the egg) before `oxide/extensions`, whose order is the file system's (not alphabetical on Linux). Loaded from `oxide/extensions`, the DLL copies itself into Oxide's folder and deletes itself from `oxide/extensions` |
| `src/Oxide/StrayExtensions.cs` | some extensions update themselves into `Interface.Oxide.ExtensionDirectory`, Oxide's own folder on Ferrite: every other `Oxide.Ext.*.dll` found there is moved over the copy in `oxide/extensions` (at load, every 30 s from `SelfRepair`, and in the `LoadExtension` prefix, which then skips the moved file), or Oxide would load two copies and .NET refuse one |
| `src/Oxide/ExtensionRescue.cs` | at the first start, extensions that failed before this one loaded: .NET keeps a failed assembly name broken in the default load context until the process ends, so they are loaded again under `FerritePort.Name` (a prefix: Oxide's compiler drops a plugin that references `Oxide.Ext.X` when no loaded extension is named X; renamed after ModFix, with every reference and `IgnoresAccessChecksTo`/`InternalsVisibleTo` to them), in dependency order |
| `src/Oxide/LoadedCopies.cs` | `oxide/data/FerritePort/loaded`: each extension as loaded (after ModFix and the rescue), which the compiler gets instead of the original file; for extensions loaded before this one, ModFix's result is computed again; at `OnModLoad` the copies this start did not make are deleted. The plugin cache keys on the stamp of the reference folders (bin, Oxide's, `oxide/extensions`, `loaded/`), not on the reference list, which changes with Oxide's compile batches |
| `src/FixCache.cs`, `src/Fingerprint.cs` | the fix cache in `oxide/data/FerritePort/cache`: an entry holds while its key (hash of the input, extension and engine versions and the DLL's module id, stamps of the server assemblies) matches; it also keeps the last outcome |
| `src/StatusBoard.cs` | what happened to every file since the start (fixes, ModFix verdict, load or reload, errors after loading), each event with its own date and time in local time, as in the day's log: `oxide/data/FerritePort/status.txt` |
| `src/Oxide/LogWatch.cs` | a `Logger` added to Oxide's root logger: reads compile, initialization, hook, timer and web request callback errors, and the reason ModFix gives while an extension loads |
| `src/Oxide/StatusCommand.cs` | a plugin loader with one core plugin, which declares the `ferriteport.status` Covalence command before `base.HandleAddedToManager`, which hands the plugin's commands to Covalence |
| `src/PluginFixes.cs`, `src/AssemblyFixes.cs` | call the engines and report what they did. ModFix already ran in the framework, so the plugin fixer runs without it, except when the source has a `cref` that names `UnityEngine`, on which ModFix may have stopped (`UnityEngine.UI.Image`, `Paint(UnityEngine.Color)`; not `UnityEngine.Component`, nor on a plain `void` method): then it runs again inside the fixer, as in the converter. Oxide's `ReferencesOnly` option only chooses the assemblies ModFix looks at: it fixes as much as on Carbon. In a test without a server, Oxide's ModFix runs only when `Oxide.Core.Ferrite.FerriteExtension` is among the `ExtensionManager`'s extensions |
| `src/ShimCatalog.cs` | gives the shims to the plugin fixer, reading the submodule's `common/shims/shims.json` and `common/shims/*.cs`, embedded in the DLL |
| `src/UnityAssemblies.cs` | the Unity assemblies in `oxide/data/FerritePort/unity`: DepotDownloader (from its GitHub release, into `tools/`) fetches `RustDedicated_Data/Managed/*.dll` of the `public` branch, then Oxide for Unity goes on top (`tools/oxide-for-unity.pending.txt` is there until it is, so an update that stopped halfway is completed at the next run); at start when an extension needs them, otherwise in the background; an update check after `OnModLoad` (on Carbon at `OnServerInitialized`) |
| `src/PortConfig.cs` | `oxide/config/FerritePort.json`: `DownloadUnityAssemblies`, `LogDays`, `IgnoredPlugins`, `IgnoredExtensions` (left alone entirely); read again when it changes, written again with the options in use when deleted |
| `src/PortLog.cs`, `src/PortFileLog.cs` | messages with the `[FerritePort] ` prefix in Oxide's log, and `oxide/logs/FerritePort/ferriteport_YYYY-MM-DD.txt` with them plus Oxide's warnings, errors and load lines. The day's file stays open and is checked before every line: on Linux a deleted open file swallows writes unseen (see the class remarks) |
| `src/SelfRepair.cs` | every 30 s, puts back what was deleted by hand: `data/FerritePort`, the config, `status.txt`, the day's log, the Unity assemblies and DepotDownloader, on Carbon Oxide for Ferrite's assemblies (in the background). `fixed/` and `cache/` come back at each file's next load |
| `src/ServerPaths.cs` | the server's folders and the extension's own, in the framework's three folders: `config/FerritePort.json` (`configs/` on Carbon), `logs/FerritePort/`, and `data/FerritePort/` with `fixed/{plugins,extensions}` (the fixed copies and reports), `loaded/` (Oxide only), `oxide/` (Carbon only), `unity/`, `tools/`, `cache/`, `temp/`. The paths above say `oxide/`; on Carbon they are under `carbon/` |
| `src/Carbon/FerritePortCarbon.cs` | `FerritePortComponent` (`ICarbonComponent`, loaded from `carbon/managed/packages` before extensions and plugins) and `FerritePortCarbonExtension` (`ICarbonExtension`, loaded from `carbon/extensions`): start, rescue of the extensions that failed before it (`ExtensionManager._created`) and of the plugins that failed to compile before it (`c.reload` after `AllPluginsLoaded`), self-install into `carbon/managed/packages` (a new version there replaces the package and runs from the next start), the `ferriteport.status` command, the stopping detection (`Shutting down Carbon`) |
| `src/Carbon/CarbonHooks.cs` | an `AssemblyConverter` inserted first among Carbon's converters (extensions, before Carbon's Oxide conversion), postfix on `AssemblyManager.Convert` (`CarbonCompatFixes`), postfix on `AssemblyContexts.Fix` (ModFix's verdict), prefix/finalizer on `ExtensionManager.Load`, postfix on the extension resolver (the runtime folder), postfix on `FerriteCompilation.Fix` (plugins, after ModFix), prefix on `ScriptCompilationThread.Start` (Unity references replaced, `JetBrains.Annotations` added where this Carbon does not give it to every plugin: Carbon reads the references before any fixer). `Find` looks for each method by its name and first parameters: Carbon adds parameters at the end, as `isQuiet` to `FerriteCompilation.Fix`, and an exact signature would silently lose the hook |
| `src/Carbon/CarbonCompatFixes.cs` | after Carbon's Oxide conversion of an extension, with Cecil: attribute type strings still naming `Oxide.References` point to Newtonsoft.Json, nested types that keep Oxide's namespace, field references on a class that only inherits the field retargeted to the declaring base |
| `src/Carbon/CarbonLibraries.cs` | Carbon's conversion drops `ExtensionManager.RegisterLibrary` calls. The engine already replaces them with a helper that works on both frameworks; for the extensions the engine could not fix, they are redirected here to `CarbonLibraries.Register`, which puts the library in `OxideMod._libraryCache` |
| `src/Carbon/CarbonPlugins.cs` | the symbols and references the plugin fixer uses on Carbon, as the converter's Carbon check does (bin minus the other OS's Steamworks, the Oxide package's assemblies, the extensions as fixed, the runtime) |
| `src/Carbon/CarbonLogWatch.cs` | Carbon's `Logger` callbacks: compile, load, hook, timer and web request callback errors (Carbon names the plugin by its title in the last two), and Carbon's shutdown line |
| `src/Carbon/OxidePackage.cs` | downloads Oxide for Ferrite (`downloads.oxidemod.com`) into `carbon/data/FerritePort/oxide`: the engines read it as references, as the converters do. Never loaded, except `Oxide.Publicize` and `Oxide.References`, in an `AssemblyLoadContext` of their own (Carbon deletes `Oxide.References`, and loading it globally breaks Newtonsoft); handed to the engines as `OxidePublicizer.Assembly`. Update check after the server starts |
| `external/rust-ferrite-port` | git submodule, pinned to a release tag. Compiled from it: `common/FerritePluginFixer.cs`, `common/UnityToFerritePatcher.cs`; embedded as text: `common/shims/*.cs` and `common/shims/shims.json` |
| `Build-Extension.ps1` | builds both DLLs into `dist` (`-Framework Oxide|Carbon` for one), the Oxide one against `-FerriteRoot` or `sdk/oxide-ferrite-linux`, the Carbon one against `-CarbonRoot` or `sdk/carbon-ferrite-linux` (downloaded with the submodule's `FerriteSdk.ps1`); each needs only its own SDK; with the system's .NET 11 SDK or a portable one downloaded into `sdk/tools/<rid>/dotnet-sdk` |
| `Update-Engines.ps1` | downloads the submodule or moves it to a release tag; stages it and writes `work/commit-message.txt` |
| `Build-Extension.sh`, `Update-Engines.sh` | the Linux launchers: they source `linux/setup.sh`, then run the `.ps1` of the same name with the same parameters |
| `linux/setup.sh` | shared by the launchers: checks x86_64 glibc Linux, installs git with the package manager (apt-get, dnf, yum, zypper, pacman), downloads the submodule when missing, then uses the submodule's `linux/bootstrap.sh` for the system packages and pwsh on .NET 11 (in `sdk/tools/linux-x64/pwsh`) |
| `.github/workflows/release.yml` | on every pushed tag, builds the two DLLs and publishes them in a GitHub release, deleting any earlier release of the same tag first |
| `.github/release-notes.md` | the part of the release description that is the same for every version |
| `.github/changelog/vX.Y.Z.md` | what is new in one version: the annotated tag message, and the top of that release's description |

`sdk/`, `dist/` and `work/` are git-ignored.

## Rules

- **History: the first version is one single commit, tagged `v1.0.0`,** made only when the
  extension works fully on Oxide for Ferrite. Until then nothing is committed: keep
  `work/commit-message.txt` and `.github/changelog/v1.0.0.md` describing the whole first version.
  After it (Carbon and later work): one commit per change, each with its own message. Never
  amend or force-push published commits. Commit and push only when the user asks; the commit
  message goes in `work/commit-message.txt`, for `git commit -F`.
- **The two READMEs must stay aligned.** `README.md`, in English, is the main one.
  `README.it.md` is identical to it, only translated into Italian: same sections, same order,
  same content, same examples. Every change made to `README.md` is made in `README.it.md` too,
  in the same commit. Code blocks stay the same, except their comments, which are translated;
  log output quoted in the text stays in English.
- **No `Co-Authored-By` line** (or any other AI attribution) in commit messages. The help of
  Claude Code is stated once, in the README's *Credits* section.
- **Release: a new tag per release, `vMAJOR.MINOR.PATCH`.** Each version gets
  `.github/changelog/vX.Y.Z.md`: first line `Oxide.Ext.FerritePort and Carbon.Ext.FerritePort
  vX.Y.Z` (the subject of the tag message, which is also the release title; v1.0.0, Oxide only,
  keeps its own), then `## What's new in vX.Y.Z` with the changes since the previous tag. The user
  creates the tag with
  `git tag -a vX.Y.Z --cleanup=whitespace -F .github/changelog/vX.Y.Z.md` and pushes it. Without
  `--cleanup=whitespace` git takes the lines that start with `#` for comments, and the tag message
  loses its headings.
- **The engines are not edited here.** A fix to an engine is made in rust-ferrite-port, released
  there, then brought here with `Update-Engines.ps1`. Only release tags, never a branch tip.
- **The extension must never break a load.** Every hook catches everything and hands on the
  bytes it received: a failure here leaves Oxide and ModFix to do what they would have done.
- C# style: Allman braces on their own lines, 4-space indent, braces on every `if`/`for`/
  `foreach` body, a blank line between members.
- The server assemblies are referenced with `Private="false"`: never shipped, never committed.
  Neither DLL references `Oxide.Publicize` or `Oxide.References`: the engines call Oxide's
  publicizer through reflection (`OxidePublicizer`). The Carbon DLL must cite no `Oxide.*`
  assembly at all, or Carbon converts it as an Oxide extension when it loads it from
  carbon/extensions; on a Carbon server the publicizer is loaded into a context of its own.
- Keep files plain ASCII where possible (not `README.it.md`, which needs Italian accents).
- Examples and documentation use fictitious names only (`MyPlugin.cs`,
  `Oxide.Ext.MyExtension.dll`, `D:\Servers\Ferrite`), never real plugins or extensions.
- The README and the release notes say the same thing about the status of Oxide and Carbon.
- Downloading anything for a test (SDK, tools) needs the user's OK first. A local build can use
  `-FerriteRoot` with an SDK already on disk.
- Edit files with the Edit/Write tools, never through python, node or sed. Keep shell commands
  statically analysable: no `cd` prefix, no `$(...)` capture, no loops or heredocs.
