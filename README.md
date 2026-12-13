# Oxide.Ext.FerritePort

**English** | [Italiano](README.it.md)

An Oxide extension that ports plugins (`.cs`) and extensions (`Oxide.Ext.*.dll`) written for
Unity-based Rust to **Ferrite**, the .NET 11 engine of the Rust dedicated server, while the server
loads them.

- It applies the fixes of [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), with
  the same engines: what its converters do on your PC, this extension does on the server.
- Nothing to convert by hand: copy the original plugins and extensions to the server as they are.
- Every fixed file is logged and saved, with a report of what changed.
- It follows each file after the fix: whether Ferrite's fixer accepted it, whether Oxide loaded
  it, the errors it raised afterwards.
- Fixes are cached: a start with nothing new costs almost nothing, and a Ferrite update fixes
  everything again from the originals.
- It downloads by itself the Unity assemblies the extension fixes need, and keeps them up to
  date.
- It writes in Oxide's own folders, as plugins do, and puts back what is deleted while the server
  runs.
- It installs itself so that it loads before every other extension, and it works from the first
  start: no restart needed.

> **Status:** Ferrite and its modding frameworks are under active development, and so is this
> project.
> - **Oxide** for Ferrite: in development, the first version is being tested on servers.
> - **Carbon** for Ferrite: next.

## Contents

- [What it does](#what-it-does)
  - [Plugins](#plugins)
  - [Extensions](#extensions)
    - [The compiler and the loaded copies](#the-compiler-and-the-loaded-copies)
  - [Load order](#load-order)
    - [What the user does](#what-the-user-does)
    - [The names, start by start](#the-names-start-by-start)
    - [Start by start](#start-by-start)
    - [Why it works this way](#why-it-works-this-way)
- [Requirements](#requirements)
- [Installation](#installation)
- [Removal](#removal)
  - [Removing the extension](#removing-the-extension)
  - [Removing its files too](#removing-its-files-too)
  - [After the removal](#after-the-removal)
- [Unity assemblies for extensions](#unity-assemblies-for-extensions)
  - [What they are for](#what-they-are-for)
  - [Automatic download](#automatic-download)
  - [Adding them by hand](#adding-them-by-hand)
  - [Without Unity assemblies](#without-unity-assemblies)
- [What it writes](#what-it-writes)
  - [The folders](#the-folders)
  - [Every file](#every-file)
  - [When something is deleted](#when-something-is-deleted)
- [Configuration](#configuration)
- [Checking the result](#checking-the-result)
  - [What it follows](#what-it-follows)
  - [The status](#the-status)
  - [When nothing fixes a file](#when-nothing-fixes-a-file)
- [The fix cache](#the-fix-cache)
  - [The originals are never touched](#the-originals-are-never-touched)
  - [When a file is fixed](#when-a-file-is-fixed)
  - [When the cache holds](#when-the-cache-holds)
  - [What the log shows](#what-the-log-shows)
- [Building](#building)
  - [What the scripts need](#what-the-scripts-need)
  - [Linux system packages](#linux-system-packages)
- [Updating the engines](#updating-the-engines)
- [Project layout](#project-layout)
- [Carbon](#carbon)
- [Limitations](#limitations)
- [Releases](#releases)
- [Support and contributing](#support-and-contributing)
- [Third-party code](#third-party-code)
- [License](#license)
- [Credits](#credits)

## What it does

Ferrite has no `UnityEngine`. It reproduces Unity's API with the same type names under the
`Ferrite.*` namespaces: `Ferrite.Vector3`, `Ferrite.GameObject`,
`Ferrite.Networking.UnityWebRequest`, and so on.

When Oxide loads a plugin on Ferrite:

- it runs Ferrite's official fixer (ModFix) in a **reduced mode**;
- in practice, that only adds `using Ferrite;` next to `using UnityEngine;`;
- a plugin that needs more than that does not compile on the server.

The most common cases:

- **Unity names written in full.** The reduced mode leaves them as they are, and they do not
  exist on Ferrite:

  | In the plugin | On Ferrite |
  |---|---|
  | `UnityEngine.Time.time` | `Ferrite.Time.time` |
  | `using Object = UnityEngine.Object;` | `using Object = Ferrite.Object;` |

- **APIs with another signature on Ferrite.** ModFix does not fix them in any mode:

  | In the plugin | On Ferrite |
  |---|---|
  | `UnityWebRequestTexture.GetTexture(url)` | `UnityWebRequestTexture.GetTexture(url, false)` |
  | `FindObjectsOfType(typeof(MyComponent))` | `FindObjectsOfType<MyComponent>()` |

- **ModFix gives up on the file.** On some sources it stops with an internal error, and the
  server log says `ModFix couldn't check this file, which is compiled as it is`: apart from the
  `using Ferrite;` Oxide adds, the plugin is compiled with no fix at all.
- **Unity assemblies in `// Reference:`.** Oxide reads these lines before any fixer runs: with
  `// Reference: Unity.Mathematics`, which does not exist on Ferrite, the plugin is dropped
  without even being compiled.

Extensions (`Oxide.Ext.*.dll`) have the same problem, already compiled:

- ModFix fixes the simple cases and refuses the rest, and an extension it refuses is not loaded;
- even when one loads, Oxide compiles plugins against the original file on disk, so the plugins
  that use it still see its Unity types and do not compile;
- Oxide has no load order, so an extension loaded before this one does not get its fixes.

This extension closes that gap as a **support extension**: it replaces neither Ferrite nor
Oxide, it works alongside them. It lets them do their work and steps in only where they fall
short, with the fixes of [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), at
the same moments and in the same order as its converters. A file that needs nothing goes through
as it is.

### Plugins

Every time Oxide compiles a plugin, the source goes through these steps:

1. **Oxide reads the file and its `// Reference:` lines.** A line that names a Unity assembly
   Ferrite lacks (`Unity.Mathematics`, `Unity.Burst`) is replaced here with the Ferrite assembly
   that holds the same types (`Ferrite.Mathematics`, `Ferrite.Jobs`). Without it, Oxide would drop
   the plugin at this point. The file is not touched, and the log says it:
   ```
   [FerritePort] MyPlugin.cs: '// Reference: Unity.Mathematics' -> Ferrite.Mathematics (Unity.Mathematics.dll does not exist on Ferrite, Oxide would not compile the plugin)
   ```
2. **Oxide runs ModFix** in its reduced mode, which adds `using Ferrite;` next to
   `using UnityEngine;`.
3. **The cache.** When nothing changed since the last time, the saved result goes straight to
   step 6 (see [The fix cache](#the-fix-cache)).
4. **The fixer compiles the plugin against the server.** It uses the same DLLs and the same
   rules as Oxide: publicized assemblies, the same symbols (`OXIDE`, `RUST`, `FERRITE`). It works
   from the compiler's errors: for each error it recognises, it looks at the real type of each
   symbol and fixes the line. For example:
   - Unity names written in full: `UnityEngine.Time.time` becomes `Ferrite.Time.time`;
   - APIs with another signature on Ferrite: `GetTexture(url)`, `FindObjectsOfType(typeof(T))`,
     `GetComponent("Name")`, `UnityWebRequest.Post` with a dictionary;
   - Harmony patches that Harmony 3, the version Ferrite ships, refuses at load time even though
     the compiler sees nothing wrong;
   - reflection lookups that find nothing on Ferrite, because the member is no longer public;
   - Unity types Ferrite does not have at all (multipart forms, `DownloadHandlerScript`,
     `NavMeshObstacle`, the part of `System.Drawing` plugins use). They are rebuilt inside the
     plugin, at the end of the file, in `FerriteShims<Plugin>`.

   Then it compiles again, as long as it finds something it knows how to fix: a fix can bring out
   errors that were hidden before.
5. **The line check.** The original lines must stay at their numbers, so that the errors Oxide
   reports still point to the right line. Each fix stays on the line it fixes, and the rebuilt
   types are the one block added, after the last line of the original. If a fix would move a
   line, all are discarded and the plugin is compiled as ModFix left it.
6. **Oxide compiles the result.** The fixed copy and its report go in `fixed/plugins/`.

The errors the fixer cannot solve stay in the report, and Oxide reports them when it compiles,
as without this extension.

### Extensions

At every server start, each extension goes through these steps:

1. **Oxide reads the DLL** from disk, into memory.
2. **The cache.** When nothing changed since the last time, the saved result goes straight to
   step 4.
3. **The converter rewrites the DLL** with Mono.Cecil, still in memory:
   - it moves to the top level the types an obfuscator nested inside `<Module>`: Mono accepts
     them, .NET 11 refuses the whole file;
   - it points every reference to a Unity type to the equivalent Ferrite type. Unity types with
     no twin become `System.Object`, and the calls that use them become empty calls: the rest of
     the extension works, those functions do not;
   - it moves the .NET library types that live in another assembly on .NET 11;
   - it adds `IgnoresAccessChecksTo` where the extension uses non-public game members: it was
     compiled against a publicized Assembly-CSharp, and .NET 11 enforces the access rules;
   - it checks that every reference left resolves on Ferrite, Oxide and .NET 11. If something
     does not resolve, the DLL is not changed and goes to ModFix as it is.

   To know what each Unity type was, it needs the Unity assemblies (see
   [Unity assemblies for extensions](#unity-assemblies-for-extensions)).
4. **Oxide runs ModFix** on the result, which accepts it, fixes it further or refuses it. The
   verdict goes in the [status](#the-status). ModFix alone refuses many extensions, and an
   extension it refuses is not loaded. Coming first, this extension hands it a DLL it can accept.
5. **The temporary name, when needed.** Only at the first start, for the extensions to rescue
   (see [Load order](#load-order)).
6. **Oxide loads the extension.** The copy handed to ModFix and the report go in
   `fixed/extensions/`, the loaded one in `loaded/`.

#### The compiler and the loaded copies

To compile a plugin that uses an extension, the compiler must know the extension's types, and to
know them it reads its file. Oxide points it to the one in `oxide/extensions`, the original,
written for Unity.

If the extension uses, for example, a type tied to `Image.Type` of `UnityEngine.UI`, the
compiler looks for `UnityEngine.UI`. Ferrite does not have it, and the plugin does not compile:

```
The type 'Image.Type' is defined in an assembly that is not referenced. You must add a reference to assembly 'UnityEngine.UI'
```

Yet the fixed extension runs in memory, where that type already points to its Ferrite twin.
Server and compiler would look at two different versions of the same extension. So:

1. when Oxide loads an extension, this extension saves the version actually loaded (after the
   fixes and after ModFix) in `oxide/data/FerritePort/loaded/Oxide.Ext.MyExtension.dll`;
2. when the compiler asks Oxide where to find `Oxide.Ext.MyExtension.dll`, the answer becomes
   that copy, instead of the file in `oxide/extensions`;
3. the compiler reads Ferrite's types, and the plugin compiles.

What stays as it is:

- the original file in `oxide/extensions` is not touched;
- an extension that nothing had to change has no copy in `loaded/`: the compiler reads the
  original;
- if `loaded/` is deleted while the server runs, the copy is written again at the next
  compilation, because the extension also keeps it in memory.

The copy also serves the rescue of the first start: an extension loaded under the temporary name
has no file with that name in `oxide/extensions`, and the compiler finds it only in `loaded/`.

### Load order

Oxide has no load order for extensions. It loads its own, then those of the game, then the
others: first those in its own folder, the one of `Oxide.Core.dll` (`oxide/.oxide` on many
hosts), then those of `oxide/extensions`, in the order the file system lists them. That order is
alphabetical on Windows, not on Linux.

To come first, the extension installs itself in Oxide's folder:

1. You put `Oxide.Ext.FerritePort.dll` in `oxide/extensions`, as any other extension.
2. At that start it copies itself into Oxide's folder and removes itself from `oxide/extensions`.
   The log says:
   ```
   [FerritePort] Installed oxide/.oxide/Oxide.Ext.FerritePort.dll and removed it from oxide/extensions: from the next start it loads before every other extension
   ```
3. From the next start it loads before every other extension.

At that first start some extensions may load before it, without its fixes. Nothing needs a
restart:

- Those that failed to load are loaded again at once, fixed. .NET does not let a name that failed
  to load be used again until the server stops, so for that start only their assembly is called
  `FerritePort.Oxide.Ext.MyExtension`. Oxide shows them under their usual name, plugins compile
  against them, and the file on disk is not touched. From the next start they load under their
  own name.
- Those that loaded keep running as ModFix left them until the next start, when they are fixed
  like the others. Plugins compile against them all the same.

Oxide's updates extract their files over its folder and leave the others alone: the extension
stays where it is.

Oxide warns at every start that an extension in its folder should be moved to
`oxide/extensions`. For this one the advice does not apply, and the extension hides that line.

#### What the user does

| Situation | What the user does | Result |
|---|---|---|
| First installation | puts `Oxide.Ext.FerritePort.dll` in `oxide/extensions` and starts | everything works at once, no restart |
| Later starts | nothing | FerritePort starts first |
| Update of FerritePort | puts the new DLL in `oxide/extensions` | the same round as the first start: rescue, then the copy in Oxide's folder is replaced |
| An update of Oxide deletes its folder | puts the DLL in `oxide/extensions` again | the same round, no restart |

On Windows it is the same. There the order is alphabetical, so at the first start
`Oxide.Ext.FerritePort.dll` comes after the extensions that begin with an earlier letter: the
rescue runs, then the installation in Oxide's folder.

#### The names, start by start

For an extension rescued at the first start:

| | First start | From the second start |
|---|---|---|
| File in `oxide/extensions` | `Oxide.Ext.MyExtension.dll`, never touched | `Oxide.Ext.MyExtension.dll`, never touched |
| Assembly name in memory | `FerritePort.Oxide.Ext.MyExtension` | `Oxide.Ext.MyExtension` |
| Copy in `fixed/extensions/` | `Oxide.Ext.MyExtension.dll` | `Oxide.Ext.MyExtension.dll` |
| Copy in `loaded/` | `FerritePort.Oxide.Ext.MyExtension.dll` | `Oxide.Ext.MyExtension.dll` (the old one is deleted) |
| Name in Oxide's commands and logs | `MyExtension` | `MyExtension` |

The name Oxide shows never changes, because the extension declares it itself and it does not
depend on the assembly name. The .NET block on a name lives only in the memory of the process, so
it is gone when the server stops. At the restart the extension loads already fixed under its own
name, and the temporary name no longer appears anywhere.

#### Start by start

| Start | What happens |
|---|---|
| **First** (the DLL is in `oxide/extensions`) | Some extensions load before FerritePort, without its fixes. Those that fail are loaded again at once, fixed, under the temporary name `FerritePort.Oxide.Ext.MyExtension`. Those that load run with ModFix alone. FerritePort copies itself into Oxide's folder. All plugins are fixed. |
| **Second** | FerritePort loads first. All extensions are fixed and load under their own name. In `loaded/` the temporary names are gone. The plugins are fixed once more, because the extensions they compile against changed. |
| **From the third** | When nothing changed, extensions and plugins come from the cache. |
| **Update of FerritePort** (new DLL in `oxide/extensions`) | Like a first start. Oxide uses the copy in `oxide/extensions`, which loads late, so the rescue under a temporary name and the extensions running with ModFix alone come back. Everything is fixed again, because the version changed. At the restart after it, everything is as at the second start. |
| **New extension added** | It loads after FerritePort and is fixed at once. The plugins are fixed again, because they depend on the extensions. |

#### Why it works this way

- **Why a temporary name.** An extension that uses Unity types, loaded without the fixes, fails:
  those types do not exist on Ferrite. .NET remembers the failure for that name until the server
  stops. Every new attempt with the same name fails at once, even with the fixed file. Under
  another name .NET treats it as a new assembly, and the load succeeds.
- **Why a prefix.** For a plugin that uses `Oxide.Ext.MyExtension`, Oxide's compiler looks for a
  loaded extension with that name. A name like `Oxide.Ext.MyExtension.FerritePort` would look
  like another extension, `MyExtension.FerritePort`, which is not loaded, and Oxide would drop the
  plugin. `FerritePort.Oxide.Ext.MyExtension` does not start with `Oxide.Ext.`: Oxide keeps seeing
  the extension under its usual name, and plugins compile against the copy in `loaded/`.
- **Why only for one start.** At the restart FerritePort loads first: the extension arrives
  already fixed at its first attempt, and there is no failure to work around.
- **Why the installation too, and not just the rescue.** The rescue is a safety net: it loads a
  second time an extension that already failed, under a name that is not its own. Better not to
  use it at every start. Installed in Oxide's folder, FerritePort starts first, and from the
  second start everything loads once, under the usual names.
- **Why plugins lose nothing.** Plugins are compiled in memory at every start. At the first they
  bind to the temporary name, from the second to the usual one. Their configuration and data are
  tied to the plugin's name, not to the extension's, so they stay where they are.
- **Why the extensions already loaded stay as they are until the restart.** Oxide loaded them
  before FerritePort could step in. A loaded extension cannot be unloaded: Oxide allows it only
  for those that declare it. Their result is computed again in `loaded/`, though, so plugins
  compile against what actually runs.
- **Why the old copies in `loaded/` are deleted.** The compiler uses only those of the current
  start, so the others would only take room. And the plugin cache depends on that folder: keeping
  it clean avoids needless fixes.

## Requirements

- A Rust dedicated server on Ferrite (the `new-engine` branch), Windows or Linux.
- Oxide for Ferrite installed on it.
- For extensions that use Unity types: the Unity assemblies, which the extension downloads by
  itself, see [Unity assemblies for extensions](#unity-assemblies-for-extensions).

Everything else the extension uses (Roslyn, Mono.Cecil, Harmony, ModFix) is already on a Ferrite
server.

## Installation

1. Download `Oxide.Ext.FerritePort.dll` from the
   [latest release](https://github.com/scalbox/Oxide.Ext.FerritePort/releases/latest).
2. Copy it into the `oxide/extensions` folder of the server. At its first start it moves itself
   into Oxide's own folder, see [Load order](#load-order).
3. Copy the original plugins into `oxide/plugins` and the original extensions into
   `oxide/extensions`, as they are.
4. Start the server, or restart it.

When the extension loads, the log shows:

```
[FerritePort] Version 1.0.0, engines of rust-ferrite-port v1.1.5
```

## Removal

**Stop the server first.** While it runs, the extension puts back its deleted folders every 30
seconds (see [When something is deleted](#when-something-is-deleted)).

### Removing the extension

The DLL can be in two places, even both at once:

| Where | When it is there |
|---|---|
| Oxide's folder, the one of `Oxide.Core.dll` (`oxide/.oxide` on many hosts) | after the first start: the extension moved itself there |
| `oxide/extensions` | if the server has not started since it was put there, or if the installation in Oxide's folder failed |

Delete `Oxide.Ext.FerritePort.dll` from both. The log says where it installed itself, in the
`Installed ...` line of the first start. On Linux the folders that start with a dot, such as
`.oxide`, are hidden: `ls -a` shows them.

### Removing its files too

The extension writes in three places only, all under its own name:

| Path | Content |
|---|---|
| `oxide/config/FerritePort.json` | the options |
| `oxide/logs/FerritePort/` | the logs |
| `oxide/data/FerritePort/` | the status, the fixed copies, the cache, the Unity assemblies, DepotDownloader |

It registers no permission or language file in Oxide, and touches nothing else. To keep the fixed
copies as a reference, for example to port a plugin by hand, copy
`oxide/data/FerritePort/fixed/` somewhere else first.

On Linux, from the server's folder:

```bash
# The extension, in both places
rm -f oxide/.oxide/Oxide.Ext.FerritePort.dll oxide/extensions/Oxide.Ext.FerritePort.dll
# Its files
rm -rf oxide/config/FerritePort.json oxide/logs/FerritePort oxide/data/FerritePort
```

On Windows, in PowerShell:

```powershell
# The extension, in both places
Remove-Item D:\Servers\Ferrite\oxide\.oxide\Oxide.Ext.FerritePort.dll, D:\Servers\Ferrite\oxide\extensions\Oxide.Ext.FerritePort.dll -ErrorAction SilentlyContinue
# Its files
Remove-Item D:\Servers\Ferrite\oxide\config\FerritePort.json, D:\Servers\Ferrite\oxide\logs\FerritePort, D:\Servers\Ferrite\oxide\data\FerritePort -Recurse -ErrorAction SilentlyContinue
```

If Oxide's folder on your server is not `oxide/.oxide`, use yours.

### After the removal

The originals in `oxide/plugins` and `oxide/extensions` were never changed, so there is nothing
to restore. At the next start Oxide loads them as if the extension had never been there. The
plugins and extensions that needed its fixes fail again as before: they do not compile, or
ModFix refuses them.

The plugins' configuration and data do not depend on this extension and stay where they are.

To leave only some files alone, without removing the extension, put them in the ignore lists of
the [configuration](#configuration).

## Unity assemblies for extensions

### What they are for

To retarget an extension, the engine must know what each Unity type it uses was: a class, a
struct, an enum, with which members. Ferrite does not have the Unity assemblies, so the extension
gets them, as the converters of rust-ferrite-port do.

Only extensions that use Unity types need them, those that reference `UnityEngine.*` or
`Unity.*`. Plugins never need them, nor do extensions that use no Unity type: they are fixed all
the same.

### Automatic download

It is on by default (`"DownloadUnityAssemblies": true`). The extension downloads:

- the DLLs of `RustDedicated_Data/Managed` of the Unity build of Rust (the `public` branch of the
  dedicated server on Steam), through [DepotDownloader](https://github.com/SteamRE/DepotDownloader),
  with an anonymous login: only those DLLs, not the whole server;
- Oxide for Unity on top of them, from downloads.oxidemod.com: many extensions cite its types.

They go in `oxide/data/FerritePort/unity`. DepotDownloader itself is downloaded once, from its
GitHub release, into `oxide/data/FerritePort/tools`, and checked against the hash GitHub
publishes.

| Situation | What happens |
|---|---|
| Missing, and an extension uses Unity types | downloaded at once: the start waits, only this once, and the log says why |
| Missing, and no extension uses them | downloaded in the background, ready for later |
| Present | once all the extensions are loaded, a check in the background fetches only the files that changed on Steam |
| Deleted while the server runs | downloaded again in the background |
| Download failed (no network, Steam down) | a warning; the extensions that need them go to ModFix as they are; tried again at the next start |

When they change, the [fix cache](#the-fix-cache) notices, and the extensions that use them are
fixed again at their next load. The Unity assemblies are not part of the release: they belong to
Unity and Facepunch, and every server downloads them from Steam itself.

### Adding them by hand

When the server cannot download from Steam (a blocked network, a host that does not let it start
programs), or to provide them yourself:

1. In `oxide/config/FerritePort.json`, set `"DownloadUnityAssemblies": false`. With the download
   on, the first check would fetch Steam's anyway, and those come first.
2. Copy all the DLLs of `RustDedicated_Data/Managed` of a Unity-based Rust server, with Oxide for
   Unity installed, into `oxide/data/FerritePort/unity`: straight into the folder, with no
   subfolders.
3. Restart the server: the extensions that use Unity types are fixed with these DLLs.

The extension counts them as present when it finds `UnityEngine.CoreModule.dll`. The converters
of rust-ferrite-port download the same DLLs into `porting/sdk/unity-linux`: they can be copied
from there too.

### Without Unity assemblies

When they are missing and the download is off, the log says which extensions cannot be fixed:

```
[FerritePort] No Unity assemblies in data/FerritePort/unity, and their download is off in config/FerritePort.json: Oxide.Ext.MyExtension.dll cannot be fixed
```

Those extensions go to ModFix as they are, as without this extension. Plugins and the other
extensions are fixed all the same.

## What it writes

### The folders

After the first start, on the server:

```
oxide/
|-- .oxide/                                   Oxide's folder, the one of Oxide.Core.dll
|   `-- Oxide.Ext.FerritePort.dll             this extension, moved here at its first start
|-- extensions/                               the original extensions, never changed
|   |-- Oxide.Ext.MyExtension.dll
|   `-- Oxide.Ext.OtherExtension.dll
|-- plugins/                                  the original plugins, never changed
|   `-- MyPlugin.cs
|-- config/
|   `-- FerritePort.json                      the options
|-- logs/
|   `-- FerritePort/
|       `-- ferriteport_2026-12-13.txt        the log of the day
`-- data/
    `-- FerritePort/
        |-- status.txt                        what happened to every file
        |-- fixed/                            the fixed copies, with their reports
        |   |-- plugins/
        |   |   |-- MyPlugin.cs
        |   |   `-- MyPlugin.cs.txt
        |   `-- extensions/
        |       |-- Oxide.Ext.MyExtension.dll       as it was handed to ModFix
        |       `-- Oxide.Ext.MyExtension.dll.txt
        |-- loaded/                           the extensions as loaded, read by the compiler
        |   `-- Oxide.Ext.MyExtension.dll
        |-- unity/                            the Unity assemblies
        |   |-- RustDedicated_Data/Managed/   those downloaded from Steam
        |   `-- .DepotDownloader/             Steam's manifests, for the updates
        |-- tools/
        |   `-- depotdownloader/              DepotDownloader
        |-- cache/                            internal: what each fix depended on
        |   |-- plugins/MyPlugin.cs.json
        |   `-- extensions/Oxide.Ext.MyExtension.dll.json
        `-- temp/                             internal: working files, emptied at every start
```

Oxide's folder is `oxide/.oxide` on many hosts; on others it has another name, and it is always
the one of `Oxide.Core.dll`.

The two copies of an extension, in `fixed/` and in `loaded/`, are not the same thing:

- `fixed/extensions/Oxide.Ext.MyExtension.dll` is the extension after the fixes of this
  extension, before ModFix: it is what is handed to ModFix;
- `loaded/Oxide.Ext.MyExtension.dll` is the extension after everything: the fixes, ModFix and,
  if any, the temporary name. It is exactly the one running on the server, and the one plugins
  compile against.

An extension that nothing had to change has no copy in `loaded/`: the compiler uses the original.

At the first start, `loaded/` is a little different:

- the extensions rescued at once (see [Load order](#load-order)) have the temporary name:
  `FerritePort.Oxide.Ext.MyExtension.dll`;
- the extensions loaded before this one are there with the result of ModFix alone.

At every start, once all the extensions are loaded, the copies that start did not make are
deleted. From the second start the temporary name is gone and `Oxide.Ext.MyExtension.dll` stays,
with the full fixes. The copy of an extension that was removed goes too.

### Every file

Like a plugin, the extension writes in Oxide's three folders, each time under its own name:

| Path | Content |
|---|---|
| `oxide/config/FerritePort.json` | The options, see [Configuration](#configuration) |
| `oxide/logs/FerritePort/ferriteport_YYYY-MM-DD.txt` | The log of the day: FerritePort's messages, plus the warnings, errors and load lines of Oxide and ModFix |
| `oxide/data/FerritePort/status.txt` | What happened to every file, see [The status](#the-status) |
| `oxide/data/FerritePort/fixed/plugins/MyPlugin.cs` | The plugin as it was compiled, after all the fixes |
| `oxide/data/FerritePort/fixed/plugins/MyPlugin.cs.txt` | Each fix with its line, before and after; the errors left |
| `oxide/data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll` | The extension as it was handed to ModFix |
| `oxide/data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll.txt` | The types retargeted, neutralized, stubbed; what could not be resolved |
| `oxide/data/FerritePort/loaded/Oxide.Ext.MyExtension.dll` | The extension as Oxide loaded it, after ModFix: plugins compile against it |
| `oxide/data/FerritePort/unity/` | The Unity assemblies, see [Unity assemblies for extensions](#unity-assemblies-for-extensions) |
| `oxide/data/FerritePort/tools/` | DepotDownloader, downloaded when the Unity assemblies are |
| `oxide/data/FerritePort/cache/` | Internal: what each fix depended on, see [The fix cache](#the-fix-cache) |
| `oxide/data/FerritePort/temp/` | Internal: working files, emptied at every start |

Admins find the options next to those of the plugins, and the log next to Oxide's. A wipe that
empties `oxide/data` only removes what the extension makes again by itself, while the
configuration, with its ignore lists, stays.

The originals in `oxide/plugins` and `oxide/extensions` are never changed. The files in `fixed/`
and `loaded/` are not backups of them: they are the fixed versions the server actually uses. The
only file the extension moves is its own, into Oxide's folder, see [Load order](#load-order).

In the log, a file fixed with nothing left to check is an info line; a file with approximate
fixes or errors left is a warning that points to its report. The logs of the last 7 days are
kept; the number is in the [configuration](#configuration).

### When something is deleted

Every 30 seconds the extension checks its files, and puts back what was deleted by hand while
the server runs. Each repair is a line in the log.

| Deleted | What happens |
|---|---|
| `config/FerritePort.json` | written again with the options in use; to go back to the defaults, delete it while the server is stopped |
| `data/FerritePort`, `status.txt` | made again, and the status written at once |
| the day's log file | created again at the next line, with a line saying it was deleted: no line is lost |
| `unity/` | downloaded again in the background, when `DownloadUnityAssemblies` is on |
| `tools/` | DepotDownloader downloaded again in the background, when `DownloadUnityAssemblies` is on |
| `fixed/`, `cache/` | made again at each file's next load; the files already loaded keep running |
| `loaded/` | written again when the compiler needs it |
| `temp/` | made again when needed |
| `Oxide.Ext.FerritePort.dll` in Oxide's folder | put it in `oxide/extensions` again: it moves itself back at that start |

A download that fails is not tried again every 30 seconds: it waits for the next start.

## Configuration

`oxide/config/FerritePort.json` is written with the defaults at the first start:

```json
{
  "DownloadUnityAssemblies": true,
  "LogDays": 7,
  "IgnoredPlugins": [],
  "IgnoredExtensions": []
}
```

| Option | Default | Meaning |
|---|---|---|
| `DownloadUnityAssemblies` | `true` | `true`: download the Unity assemblies from Steam and keep them up to date. `false`: download nothing; you provide them, see [Adding them by hand](#adding-them-by-hand), or the extensions that need them go to ModFix as they are |
| `LogDays` | `7` | Days of logs kept in `oxide/logs/FerritePort`; older ones are deleted at every start. `0` keeps them all |
| `IgnoredPlugins` | `[]` | Plugins the extension leaves alone, by name: `"MyPlugin"` or `"MyPlugin.cs"` |
| `IgnoredExtensions` | `[]` | Extensions the extension leaves alone, by name: `"Oxide.Ext.MyExtension"` or `"Oxide.Ext.MyExtension.dll"` |

A plugin or extension in the ignore lists is not looked at at all: no fix, no cache, no status.
Oxide and ModFix load it as they would without this extension. Use them for files already
ported to Ferrite by their authors, or to compare a file with and without the fixes.

An example:

```json
{
  // Unity assemblies copied by hand into oxide/data/FerritePort/unity
  "DownloadUnityAssemblies": false,
  "LogDays": 14,
  "IgnoredPlugins": [ "MyPlugin" ],
  "IgnoredExtensions": [ "Oxide.Ext.MyExtension.dll" ]
}
```

The file is read again whenever it changes, with no restart:

| Change | When it applies |
|---|---|
| `IgnoredPlugins` | at the plugin's next load (`oxide.reload MyPlugin`) |
| `IgnoredExtensions` | at the next restart: extensions load only at start |
| `DownloadUnityAssemblies` | at the next restart for the download at start; the repair of deleted files follows it at once |
| `LogDays` | at the next restart |

`//` comments and trailing commas are allowed. When the file is not valid JSON, the extension says
so in the log and uses the defaults until it is fixed, without writing over it. Deleted while the
server runs, it is written again with the options in use; to go back to the defaults, delete it
while the server is stopped.

## Checking the result

A fix is checked before it is used: a plugin must compile on Ferrite, the references of an
extension must exist on Ferrite. That a file compiles does not prove that it works in game, so
the extension also follows what happens to it next.

### What it follows

| Check | Plugins | Extensions |
|---|---|---|
| Fixes applied, errors left | yes | yes |
| Verdict of Ferrite's fixer (ModFix) | it runs before the fixes | accepted, or refused with its reason |
| Loaded by Oxide | compiled, initialized, loaded | loaded, or why not |
| Errors afterwards | errors in its hooks | errors that name the extension |

Oxide reports most of these things only in its log: the extension reads the log as it is written
and puts each message with its file.

### The status

`oxide/data/FerritePort/status.txt` is rewritten at every start and after every change: a load,
a reload, an error. The `ferriteport.status` command, from the server console, RCON or an admin,
shows the same thing:

```
FerritePort 1.0.0, engines of rust-ferrite-port v1.1.5
Server started 2026-12-12 18:28:40, updated 2026-12-12 18:30:00 (times are UTC+00:00)

Needs attention: MyPlugin.cs
Left alone (config/FerritePort.json): MyOtherPlugin
Unity assemblies: present, up to date, checked 2026-12-12 18:31:12

Extensions (1)
  Oxide.Ext.MyExtension.dll
    fixes:          2026-12-12 18:28:44  fixed for Ferrite, 12 Unity types remapped, 0 neutralized, 0 calls stubbed, see data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll.txt (from cache)
    Ferrite fixer:  2026-12-12 18:28:44  accepted
    load:           2026-12-12 18:28:44  loaded
    run time:       no errors

Plugins (1)
  MyPlugin.cs  [needs attention]
    fixes:          2026-12-12 18:29:10  3 fixes (1 approximate), see data/FerritePort/fixed/plugins/MyPlugin.cs.txt
    load:           2026-12-12 18:29:12  loaded
    run time:       2026-12-12 18:29:55  2 errors, last: hook OnPlayerConnected: NullReferenceException: Object reference not set to an instance of an object
```

Every line has the time of its own event, in the server's local time, as in the day's log, so
each line matches a line of the log: when the file was fixed (or taken from the cache), judged by
ModFix, loaded, and when it raised its last error. A plugin loaded again after the start says
`reloaded`; an extension rescued at the first start says `loaded as FerritePort.Oxide.Ext.MyExtension
until the next start`, see [Load order](#load-order). When the server stops, the first line says
`stopped` and when, and each file keeps how it did while the server ran: the plugins Oxide
unloads on its way out are not marked `unloaded`.

For a problem report, `status.txt` and the day's file in `oxide/logs/FerritePort` usually tell
the whole story.

A file needs attention when it has approximate fixes or errors left, when it was refused or not
loaded, or when it raised errors after loading.

### When nothing fixes a file

The log has a warning for it, and its report lists what is left: the errors with their line, or
the types and members that do not exist on Ferrite. From there:

- the fix belongs in the engines: open an issue on
  [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port/issues) with the report. Once
  a release of the engines has the fix, a release of this extension brings it to the server;
- or the author of the plugin or extension updates it for Ferrite.

## The fix cache

### The originals are never touched

Oxide reads each plugin and extension from disk and keeps a copy in memory. The extension fixes
that copy, and Oxide compiles or loads the result. The files in `oxide/plugins` and
`oxide/extensions` stay as you copied them, byte for byte:

- to update a plugin or an extension, replace the original as usual: the new version is fixed
  from scratch;
- to remove this extension, just remove it: at the next start Oxide loads the originals as if it
  had never been there.

The result is saved apart, in `oxide/data/FerritePort` (see [What it writes](#what-it-writes)):

- in `fixed/`, the fixed copy of each file, with its `.txt` report;
- in `loaded/`, the extensions as Oxide loaded them, for the compiler;
- in `cache/`, what each fix depended on.

A file that needs no fix has no copy in `fixed/`: Oxide uses the original.

Do not edit the copies in `fixed/`: they are not meant for that. A copy that no longer matches
the saved one is discarded, and the file is fixed again from the original. To change a plugin,
edit the original in `oxide/plugins`.

### When a file is fixed

When Oxide loads it, never at another time:

| File | When |
|---|---|
| Plugin | every time Oxide compiles it: at server start, when the `.cs` changes on disk (Oxide reloads it by itself), with `oxide.reload MyPlugin` or `oxide.load MyPlugin` |
| Extension | at server start: Oxide loads extensions only then |

Each time, before fixing, the extension looks in the cache.

### When the cache holds

Fixing takes time: the plugin fixer reads every server assembly before its first fix. So each
result is saved in `cache/` with what it depends on:

- the file itself, after ModFix for plugins;
- the version of this extension and of the engines;
- the server assemblies: Ferrite, Oxide, the other extensions, the Unity assemblies.

When the file loads again with none of these changed, the saved result is used at once, without
even starting the engine. When something changes, the file is fixed again, always from the
original:

| What changes | What is fixed again |
|---|---|
| a plugin or an extension (new version, an edit) | that file |
| another extension, added, removed or updated | all plugins and all extensions, which depend on it |
| the Unity assemblies (an update from Steam) | the extensions |
| Ferrite or Oxide (a server update) | everything |
| this extension or its engines (a new release) | everything |

A file is fixed again also when its copy in `fixed/`, its report or its entry in `cache/` were
deleted or edited.

After the very first start the plugins are fixed once more, at the second: the extensions they
compile against go from their temporary names to their own (see [Load order](#load-order)). From
the third start on they come from the cache.

The cache can be deleted at any time: each file is fixed again at its next load.

### What the log shows

A fix taken from the cache ends with `(from cache)`:

```
[FerritePort] MyPlugin.cs: 2 fixes, see data/FerritePort/fixed/plugins/MyPlugin.cs.txt (from cache)
```

The cache also keeps how the file did the last time. If a fixed file failed to load or raised
errors, the log recalls it as soon as the file is loaded again:

```
[FerritePort] MyPlugin.cs: the last time it was loaded like this: loaded, then errors at run time: hook OnServerInitialized: NullReferenceException: Object reference not set to an instance of an object.
```

## Building

Clone the repository with its submodule, which holds the engines:

```powershell
git clone --recursive https://github.com/scalbox/Oxide.Ext.FerritePort.git
```

Build against the server assemblies, downloaded into `sdk` on first use (the server DLLs from
Steam, Oxide for Ferrite from downloads.oxidemod.com).

On **Windows**:

```powershell
.\Build-Extension.ps1
```

On **Linux**:

```bash
./Build-Extension.sh
```

Or against a Ferrite server already on disk, without downloading the server assemblies.

On **Windows**:

```powershell
.\Build-Extension.ps1 -FerriteRoot D:\Servers\Ferrite
```

On **Linux**:

```bash
./Build-Extension.sh -FerriteRoot /srv/ferrite
```

The DLL is written to `dist/Oxide.Ext.FerritePort.dll`. `-Help` lists every parameter. On Linux
the GNU-style options work too: `--help`, `--ferrite-root /srv/ferrite`.

### What the scripts need

| Tool | On Windows | On Linux |
|---|---|---|
| **PowerShell 7** | installed by hand: the `.ps1` scripts run in it | found on the system or in `sdk/tools/linux-x64/pwsh`; otherwise the official archive (7.7 or later, on .NET 11) is downloaded there from GitHub, SHA-256 checked |
| **.NET 11 SDK** | found on the system or in `sdk/tools/win-x64/dotnet-sdk`; otherwise the official archive is downloaded there from Microsoft, SHA-512 checked | the same, in `sdk/tools/linux-x64/dotnet-sdk` |
| **git** | installed by hand; when it is missing, the scripts give the command: `winget install --id Git.Git -e` | installed with the package manager, see below |
| **DepotDownloader** | downloaded into `sdk/tools/win-x64/depotdownloader` with the server assemblies | the same, in `sdk/tools/linux-x64/depotdownloader` |

Apart from git and the Linux system packages, nothing is installed on the system: the portable
tools stay in `sdk/tools`. Each system keeps its own folder, so Windows and Linux can work on the
same project folder (WSL, a dual boot, a network share). To start again from scratch, delete
`sdk`.

### Linux system packages

`Build-Extension.sh` and `Update-Engines.sh` prepare the system, then run the `.ps1` script of
the same name with the same parameters. At every start, except for the help, they check for:

- `git`;
- the commands `curl`, `tar` and `gzip`, and the CA certificates;
- the libraries ICU, OpenSSL (3 or 1.1), zlib, libstdc++ and libgcc, which PowerShell and .NET
  need.

If something is missing, they install it with the package manager they find: `apt-get` (Debian,
Ubuntu), `dnf` or `yum` (Fedora, RHEL, Rocky, Alma), `zypper` (openSUSE) or `pacman` (Arch).

- They run the package manager directly as root, otherwise through `sudo`, which may ask for
  your password.
- When nothing is missing they install nothing and need no privileges.
- If ICU cannot be installed, .NET runs without it, in globalization-invariant mode: the build
  does not need it.
- Only x86_64 with glibc is supported: Alpine and other musl-based systems, and ARM, are not,
  because DepotDownloader has no build for them.

The checks for the libraries and for PowerShell are those of the engines' own Linux launcher,
`external/rust-ferrite-port/linux/bootstrap.sh`, so the two projects install the same things.
When the engines are missing, `Update-Engines.sh` and `Build-Extension.sh` install git first and
download them.

## Updating the engines

The engines come from rust-ferrite-port, a git submodule in `external/rust-ferrite-port`, pinned
to one of its releases. `Update-Engines` downloads it when missing and moves it to another
release.

On **Windows**:

```powershell
# Show the current version and the published ones
.\Update-Engines.ps1 -List

# Move to the latest release
.\Update-Engines.ps1

# Move to a given release
.\Update-Engines.ps1 -Version v1.1.5
```

On **Linux**:

```bash
# Show the current version and the published ones
./Update-Engines.sh -List

# Move to the latest release
./Update-Engines.sh

# Move to a given release
./Update-Engines.sh -Version v1.1.5
```

It stages the change and writes `work/commit-message.txt`. Then:

1. build with `.\Build-Extension.ps1`, or `./Build-Extension.sh` on Linux;
2. commit with `git commit -F work/commit-message.txt`.

Only releases are used, never the tip of rust-ferrite-port's main branch: every release of the
extension says which release of the engines it is built with.

## Project layout

```
Oxide.Ext.FerritePort/
  Oxide.Ext.FerritePort.csproj   the project, built as Oxide.Ext.FerritePort.dll
  Build-Extension.ps1            builds the DLL into dist
  Build-Extension.sh             the same on Linux: prepares the system, then runs the .ps1
  Update-Engines.ps1             downloads or moves the engines
  Update-Engines.sh              the same on Linux: prepares the system, then runs the .ps1
  linux/setup.sh                 what the two Linux launchers share: git, system packages, pwsh
  src/                           the extension
    FerritePortExtension.cs        the Oxide extension: load, version, rescue
    LoadHooks.cs                   where the fixes plug into Oxide
    PluginFixes.cs                 the plugin fixes
    ReferenceFixes.cs              the '// Reference: Unity.X' lines of plugins
    AssemblyFixes.cs               the extension fixes
    ExtensionRescue.cs             loads again the extensions that failed before this one
    LoadedCopies.cs                the extensions as loaded, for the compiler
    SelfInstall.cs                 moves the extension into Oxide's folder
    ShimCatalog.cs                 the types rebuilt in plugins, from the engines' shims.json
    FixCache.cs, Fingerprint.cs    the fix cache and the hashes it is keyed on
    StatusBoard.cs                 what happened to every file: status.txt
    LogWatch.cs                    reads Oxide's log for load and hook errors
    StatusCommand.cs               the ferriteport.status command
    UnityAssemblies.cs             downloads and updates the Unity assemblies
    PortConfig.cs                  config/FerritePort.json
    PortLog.cs, PortFileLog.cs     the messages, in Oxide's log and in logs/FerritePort
    SelfRepair.cs                  puts back what is deleted while the server runs
    ServerPaths.cs                 the server's folders and the extension's own
  external/rust-ferrite-port/    the engines (git submodule)
  .github/                       the release workflow, its notes and the changelog
```

Folders that git ignores: `sdk` (server assemblies and portable tools), `dist` (the DLL), `work`
(working files).

## Carbon

Carbon loads Oxide extensions too, but it compiles plugins and loads extensions with its own
loader, which does not go through the points this extension hooks into. Carbon support comes
next, ideally in the same DLL, which will detect the framework it runs on.

## Limitations

- **Plugins that require other plugins** (`// Requires:`): the required plugin's types are not
  known to the fixer, and show up as errors left in the report. The fixes that do not depend on
  them are applied all the same.
- **Extensions loaded before this one**, at its first start and at the first start after an
  update of it only: those that loaded run without
  its fixes until the next start; those rescued under a temporary name may miss a lookup of their
  own name as text, which is rare. See [Load order](#load-order).
- **Approximate fixes**: some Unity features have no exact counterpart in Ferrite. The report
  marks them, and they deserve a test in game.
- **Performance**: the first plugin fixed after a start takes a few seconds more, while the
  fixer reads the server assemblies; the next ones reuse them. Plugins taken from the
  [cache](#the-fix-cache) skip this.
- **Errors after loading**: they are told apart by what Oxide writes in its log. An error in an
  extension's code is attributed to it only when the message names the extension.
- **Downloads from the server**: the Unity assemblies need the server to reach Steam, GitHub and
  downloads.oxidemod.com. Where the host blocks them, provide the assemblies yourself, see
  [Unity assemblies for extensions](#unity-assemblies-for-extensions). Oxide for Unity is
  downloaded unverified: oxidemod.com publishes no hash for its packages.

## Releases

Every version gets its own git tag, `vMAJOR.MINOR.PATCH`. Each tag pushed to GitHub starts the
`Release` workflow, which:

- builds `Oxide.Ext.FerritePort.dll`, with the version of the tag;
- attaches it to a GitHub release with the same name, next to the source archives GitHub adds;
- writes the release description: first what is new in that version, from
  `.github/changelog/<tag>.md` (also the message of the annotated tag), then the version of
  rust-ferrite-port the engines come from, then `.github/release-notes.md`, the part that is the
  same for every version.

A tag deleted and pushed again rebuilds its release from scratch.

## Support and contributing

- **Problems or questions:** open an
  [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues), with
  `oxide/data/FerritePort/status.txt`, the day's file in `oxide/logs/FerritePort` and the report
  of the file, in `oxide/data/FerritePort/fixed`.
- **Private contact:** message **Scalbox** on Discord: <https://scalbox.com/discord>.
- **Contributing:** volunteers for testing and development are welcome. Get in touch through an
  issue or on Discord.

## Third-party code

The plugins and extensions this extension fixes are someone else's product. The copies saved in
`oxide/data/FerritePort` are modified copies:

- use them on your own server only;
- do not redistribute them.

## License

[MIT](LICENSE).

## Credits

Developed with the help of [Claude Code](https://claude.com/claude-code).
