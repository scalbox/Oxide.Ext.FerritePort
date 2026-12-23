# Oxide.Ext.FerritePort and Carbon.Ext.FerritePort

**English** | [Italiano](README.it.md)

> **Related projects, 100% compatible with Oxide and Carbon for Ferrite:**
>
> - **[Rust All-in-One Pterodactyl Egg](https://github.com/scalbox/rust-all-in-one-ferrite-pterodactyl-egg)**:
>   a single Pterodactyl egg for classic and Ferrite Rust servers (the `new-engine` branch), with
>   Vanilla, Oxide and Carbon, and a Docker image made for Ferrite. It installs, updates and
>   repairs the server and the chosen framework by itself, and on Ferrite it keeps the most used
>   extensions up to date without manual uploads.
> - **[rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port)**: the scripts, for Windows
>   and Linux, that port to Ferrite, right on your PC, the Oxide and Carbon plugins (`.cs`) and
>   extensions (`.dll`) written for Unity-based Rust. Every file is fixed, checked against the
>   Ferrite, Oxide and Carbon assemblies, and written to a separate folder, ready to copy to the
>   server. This extension uses the same engines: the scripts stay useful to check the files
>   before uploading them, and for servers where you would rather not add an extension.

Two DLLs, `Oxide.Ext.FerritePort.dll` for **Oxide** and `Carbon.Ext.FerritePort.dll` for
**Carbon**, that port plugins (`.cs`) and extensions (`Oxide.Ext.*.dll`, and on Carbon also the
other DLLs in `carbon/extensions`) written for Unity-based Rust to **Ferrite**, the .NET 11 engine
of the Rust dedicated server, while the server loads them.

- It works the same way on Oxide and on Carbon: one DLL each, with the same fixes and the same
  engines (see [Why two DLLs](#why-two-dlls)).
- It applies the fixes of [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), with
  the same engines: what its converters do on your PC, this extension does on the server.
- Nothing to convert by hand: copy the original plugins and extensions to the server as they are.
- Every fixed file is logged and saved, with a report of what changed.
- It follows each file after the fix: whether Ferrite's fixer accepted it, whether Oxide or Carbon
  loaded it, the errors it raised afterwards.
- Fixes are cached: a start with nothing new costs almost nothing, and a Ferrite update fixes
  everything again from the originals.
- It downloads by itself the Unity assemblies the extension fixes need, and keeps them up to
  date.
- It writes in the framework's own folders, as plugins do, and puts back what is deleted while
  the server runs.
- It installs itself so that it loads before every other extension, and it works from the first
  start: no restart needed.

> **Status:** 100% compatible with **Oxide** for Ferrite and with **Carbon** for Ferrite, in the
> same way: see [Oxide and Carbon](#oxide-and-carbon). Ferrite and its modding frameworks change
> often, and this project follows them at every update.

> **Volunteers wanted!** If you run a Ferrite server with Oxide or Carbon and want to help test
> plugins and extensions, or if you code in C# and want to help with the development, get in
> touch: open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) or message me on
> Discord, **Scalbox**: <https://scalbox.com/discord>. See [Contributing](#contributing).

## Plugins or extensions that do not work

If a plugin or an extension still does not compile or does not work, even with the latest version
of FerritePort:

1. open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) on this repository;
2. attach these files, from the framework's folder (`oxide/` or `carbon/`):
   - `data/FerritePort/status.txt`;
   - the day's log, in `logs/FerritePort`;
   - the report of the file, the `.txt` in `data/FerritePort/fixed`;
   - if the problem shows up at server start, the console log of that start: FerritePort's day
     log keeps, of the framework's lines, only the warnings, the errors and the load lines;
   - on Carbon, if the log says `This Carbon has no ...` or FerritePort does not start, also
     `carbon/logs/Carbon.Harmony.log`;
3. instead of the plugin or extension, give its name, its version and the link to the page you
   downloaded it from.

**Never upload the plugin or extension in an issue, nor its fixed copies**, above all if it is a
paid one: an issue is public, and the file belongs to its author.

If the original is needed for the tests, we ask you for it privately:

- if you opened an issue, we contact you there to have it sent privately;
- if you wrote to us on Discord, with a private message on Discord.

> **The file is used for the tests only, and then deleted.**

For questions, or if you would rather not open an issue, message **Scalbox** on Discord:
<https://scalbox.com/discord>.

To find out by yourself what happens, see [Checking the result](#checking-the-result) and
[Common errors on the server](#common-errors-on-the-server).

## Contents

- [Plugins or extensions that do not work](#plugins-or-extensions-that-do-not-work)
- [What it does](#what-it-does)
  - [Plugins](#plugins)
  - [Extensions](#extensions)
    - [The compiler and the loaded copies](#the-compiler-and-the-loaded-copies)
  - [Load order](#load-order)
    - [The first start](#the-first-start)
    - [What the user does](#what-the-user-does)
    - [Temporary names on Oxide](#temporary-names-on-oxide)
    - [Start by start](#start-by-start)
    - [Why it works this way](#why-it-works-this-way)
- [Oxide and Carbon](#oxide-and-carbon)
  - [Carbon's current build and the earlier ones](#carbons-current-build-and-the-earlier-ones)
  - [Why two DLLs](#why-two-dlls)
  - [How they are built](#how-they-are-built)
  - [Where they install themselves](#where-they-install-themselves)
- [Requirements](#requirements)
- [Installation](#installation)
  - [What you see at the first start](#what-you-see-at-the-first-start)
- [Removal](#removal)
  - [Removing the extension](#removing-the-extension)
  - [Removing its files too](#removing-its-files-too)
  - [After the removal](#after-the-removal)
- [Unity assemblies for extensions](#unity-assemblies-for-extensions)
  - [What they are for](#what-they-are-for)
  - [Automatic download](#automatic-download)
  - [Adding them by hand](#adding-them-by-hand)
  - [Without Unity assemblies](#without-unity-assemblies)
- [Oxide for Ferrite's assemblies on Carbon](#oxide-for-ferrites-assemblies-on-carbon)
- [What it writes](#what-it-writes)
  - [The folders](#the-folders)
  - [Every file](#every-file)
  - [When something is deleted](#when-something-is-deleted)
- [Configuration](#configuration)
- [Checking the result](#checking-the-result)
  - [What it follows](#what-it-follows)
  - [The status](#the-status)
  - [The reports](#the-reports)
  - [When nothing fixes a file](#when-nothing-fixes-a-file)
- [Common errors on the server](#common-errors-on-the-server)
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
- [Limitations](#limitations)
- [Releases](#releases)
- [Support and contributing](#support-and-contributing)
  - [A plugin or an extension does not work or does not compile](#a-plugin-or-an-extension-does-not-work-or-does-not-compile)
  - [Questions and private contact](#questions-and-private-contact)
  - [Contributing](#contributing)
- [Third-party code](#third-party-code)
- [License](#license)
- [Credits](#credits)

## What it does

Ferrite has no `UnityEngine`. It reproduces Unity's API with the same type names in the
`Ferrite.*` namespaces: `Ferrite.Vector3`, `Ferrite.GameObject`,
`Ferrite.Networking.UnityWebRequest`, and so on.

When Oxide or Carbon loads a plugin on Ferrite, it runs Ferrite's official fixer (ModFix), which
turns Unity's names into Ferrite's, in the same way on both:

| In the plugin | After ModFix |
|---|---|
| `using UnityEngine;` | `using UnityEngine; using Ferrite;` |
| `UnityEngine.Time.time` | `Ferrite.Time.time` |
| `using Object = UnityEngine.Object;` | `using Object = Ferrite.Object;` |

For many plugins this is enough. A plugin that needs more is not compiled on the server, or
compiles and then fails while it runs. The most common cases, which this extension fixes:

- **APIs with another signature on Ferrite.** ModFix does not fix them:

  | In the plugin | On Ferrite |
  |---|---|
  | `UnityWebRequestTexture.GetTexture(url)` | `UnityWebRequestTexture.GetTexture(url, false)` |
  | `FindObjectsOfType(typeof(MyComponent))` | `FindObjectsOfType<MyComponent>()` |

- **ModFix gives up on the file.** On some sources it stops with an internal error, and the
  server log says so (`ModFix couldn't check this file, which is compiled as it is`): the plugin is
  compiled without ModFix's fixes, so even its `UnityEngine.Time.time` stays as it is. The most
  common cause is a documentation comment with a Unity name of three parts or more, such as
  `/// <see cref="UnityEngine.UI.Image"/>`, or with one among a method's parameters, such as
  `/// <see cref="Paint(UnityEngine.Color)"/>`.
- **Types Ferrite does not have**, such as Unity's multipart forms, `NavMeshObstacle` or
  `DownloadHandlerScript`.
- **Unity assemblies in `// Reference:`.** Oxide and Carbon read these lines before any fixer.
  With `// Reference: Unity.Mathematics`, which does not exist on Ferrite, Oxide drops the plugin
  without even compiling it, and Carbon compiles it without that reference, so with errors.

Extensions (`Oxide.Ext.*.dll`, and on Carbon every DLL in `carbon/extensions`) have the same
problem, already compiled:

- ModFix fixes the simple cases and refuses the rest, and an extension it refuses is not loaded;
- on Oxide, even when an extension loads, plugins are compiled against the original file on
  disk, so they still see its Unity types and do not compile;
- on Carbon, Oxide extensions go through Carbon's converter, which stops on some of them, leaves
  some references to Oxide that do not resolve on Ferrite and drops the libraries they register;
- neither Oxide nor Carbon has a load order between extensions, so an extension loaded before
  this one does not get its fixes.

This extension closes that gap as a **support extension**: it replaces neither Ferrite nor the
framework, Oxide or Carbon, but works alongside them. It lets them do their work and steps in
only where they fall short, with the fixes of
[rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port), at the same moments and in the
same order as its converters. A file that needs nothing goes through as it is.

### Plugins

Every time Oxide or Carbon compiles a plugin, the source goes through these steps:

1. **The framework reads the file and its `// Reference:` lines.** A line that names a Unity
   assembly Ferrite lacks (`Unity.Mathematics`, `Unity.Burst`) is replaced here with the Ferrite
   assembly that holds the same types (`Ferrite.Mathematics`, `Ferrite.Jobs`). Without it, Oxide
   would drop the plugin at this point, and Carbon would compile it without that reference. The
   file is not touched, and the log says it:
   ```
   [FerritePort] MyPlugin.cs: '// Reference: Unity.Mathematics' -> Ferrite.Mathematics (Unity.Mathematics.dll does not exist on Ferrite, Oxide would not compile the plugin)
   ```
   On Carbon the line ends with `Carbon would compile the plugin without it`. When no Ferrite
   assembly holds those types, the log says so (`... names an assembly Ferrite lacks, and no
   Ferrite assembly replaces it`, followed by `Oxide does not compile the plugin` or
   `Carbon compiles the plugin without it`): it needs a fix in the engines or a version of the
   plugin for Ferrite.

   `JetBrains.Annotations` (`[UsedImplicitly]`, `[CanBeNull]`, ...) came with the game on Unity.
   Oxide and the current build of Carbon give it to every plugin. Earlier builds of Carbon give it
   only to the plugins that name it in a `// Reference:` line: there, a plugin that uses it
   without that line gets it here.
2. **The framework runs ModFix**, which turns Unity's names into Ferrite's and adds
   `using Ferrite;` next to `using UnityEngine;`. When ModFix stops on the file because of a
   documentation comment, such as `cref="UnityEngine.UI.Image"`, the framework's log says so, and
   step 4 does the work ModFix could not do: it fixes the comment (`cref="Ferrite.UI.Image"`), then
   runs ModFix again.
3. **The cache.** If nothing changed since last time, the saved result goes straight to step 6
   (see [The fix cache](#the-fix-cache)).
4. **The fixer compiles the plugin against the server.** It uses the same assemblies and the same
   rules as Oxide: publicized assemblies, the same symbols (`OXIDE`, `RUST`, `FERRITE`). On Carbon
   it also compiles it as Carbon does: the `CARBON` symbol, its translator of Oxide's APIs, its
   own publicized assemblies. It works on the compiler errors: for each error it recognises it
   looks at the real type of every symbol and fixes the line:

   | In the plugin | In the fixed plugin |
   |---|---|
   | `UnityEngine.X` left by ModFix, also in the `cref` of a documentation comment | `Ferrite.X` |
   | `using UnityEngine.UI;` and the others like it, without the Ferrite one | `using UnityEngine.UI; using Ferrite.UI;` |
   | `UnityWebRequestTexture.GetTexture(url)` | `GetTexture(url, false)` |
   | `UnityWebRequest.Post(url, dictionary)` | `Post` with a `WWWForm` that has the same fields |
   | `UnityWebRequest.Post` with a multipart form, `WWWForm` with `AddBinaryData` | `FerriteMultipartForm`, rebuilt in the plugin, which sends the same fields and files |
   | `FindObjectsOfType(typeof(T))` | `FindObjectsOfType<T>()` |
   | `GetComponent("Name")` | a search by name among the object's components |
   | `ScriptableObject.CreateInstance("T")` | `CreateInstance(typeof(T))` |
   | `Random.ColorHSV(...)` with fewer than 8 arguments | all 8, with Unity's default values |
   | `Vector3.fwd` | `Vector3.forward` |
   | `Matrix4x4.LookAt(from, to, up)` | the same matrix, built with `Matrix4x4.TRS` |
   | `PhysicsScene` queries, such as `Raycast` | the same queries of `Physics` |
   | `body.automaticInertiaTensor = v` | `if (v) body.ResetInertiaTensor()` |
   | `body.maxLinearVelocity`, `joint.xDrive`, `yDrive`, `zDrive` | components rebuilt in the plugin |
   | `FileStorage.server.Store(...)` | `StoreByCrc(...)`, where it exists |
   | `string.Join(...)`, ambiguous on .NET 11 | the same call, with the type of the list written out |
   | `out string x`, where the parameter has another type | `out var x` |
   | a `protected` override of a member the server makes public | a `public` override |
   | `player.userID.Get()`, `EncryptedValue<ulong>`, where they no longer compile | `(ulong)player.userID`, `ulong`: Ferrite no longer has `EncryptedValue` |
   | a method that takes an `EncryptedValue<T>`, next to the same method that takes a `T` | commented out, because the two would now be the same: its callers use the other one |
   | a call that skips a parameter whose default value was moved to an overload (see [Extensions](#extensions)) | the same call, with that value written out |

   A few rarer ways of writing these stay as errors in the report: `AddBinaryData` on a `WWWForm`
   that is not created in the same method, `maxLinearVelocity` changed with `++` or passed as
   `ref`, `automaticInertiaTensor` or a drive assigned inside another expression.

   It also fixes what is not a compiler error, and rebuilds what is missing:
   - `using Ferrite;` goes before `using UnityEngine;`, on the same line, where Oxide looks for it.
     When it is the only change, the plugin goes on as it was;
   - Harmony patches that Harmony 3, the version Ferrite ships, refuses at load time even though
     the compiler sees nothing wrong: the `__instance` type is fixed only if the plugin still
     compiles, otherwise the report marks it to check;
   - reflection lookups that find nothing on Ferrite, because the member is no longer public:
     `GetMethod`, `GetField` and `GetProperty` on a `typeof(...)`, with the member's name written in
     the code. It adds `BindingFlags.NonPublic` when the `BindingFlags` are explicit and exactly one
     member matches; without `BindingFlags`, or with several members or none, the report marks the
     line to check. Lookups written in another way are not examined;
   - types and members Ferrite does not have (multipart forms, `DownloadHandlerScript`,
     `NavMeshObstacle`, `Rigidbody.maxLinearVelocity`, the drives of `ConfigurableJoint`) are
     rebuilt inside the plugin, at the end of the file, in `FerriteShims<Plugin>`;
   - so is the part of `System.Drawing` plugins use (`Bitmap`, `Graphics`, `ImageFormat`, ...),
     which lives in `System.Drawing.Common`. .NET 11 does not have it on Linux; Carbon's current
     build gives it to plugins, but on Linux it compiles and then fails when the plugin runs. Next
     to `using System.Drawing;` the fixer writes that the rebuilt types are the ones to use
     (`using Bitmap = global::FerriteShimsMyPlugin.Bitmap;`). `Color`, `Point`, `Rectangle` and
     `Size` are part of .NET and stay the original ones. Text (`DrawString`, `Font`) and lines
     (`Pen`) are not rebuilt: a plugin that draws them keeps its errors;
   - a plugin that uses `JetBrains.Annotations` gets the line
     `// Reference: JetBrains.Annotations`.

   On Carbon, it also fixes what only Carbon refuses:
   - an Oxide method passed as a delegate, such as `AddToGroup = permission.AddUserGroup;`,
     becomes a lambda;
   - `Interface.Oxide.PluginLoaded(p)` becomes `(p != null && p.IsLoaded)`;
   - `library.GetFunction("Name")` becomes `library.GetType().GetMethod("Name")` (approximate);
   - `IsSteamId()`, `userID.Get()`, `EncryptedValue<T>` and the `[OnlinePlayers]` attribute, only
     on earlier builds of Carbon: the current one has them, and the plugin keeps them as they are
     (see [Carbon's current build and the earlier ones](#carbons-current-build-and-the-earlier-ones));
   - `Get()` on another value the game no longer wraps, such as `serverEntities.entityList.Get()`,
     is removed where Carbon does not have it: what is left is the value `Get()` returned.

   The plugins named in `// Requires:` lines are looked for in the plugins folder, those they
   require too, and fixed along with the plugin, for the check only, as the converter does:
   without them their types would show up as errors. The report says which ones it found. They
   are neither written nor handed to the framework, which compiles each one in its turn.

   Then it compiles again, as long as it finds something it knows how to fix: a fix can bring out
   errors that were hidden before.
5. **The line check.** The original lines must stay at their numbers, so that the errors the
   framework reports still point to the right line. Each fix stays on the line it fixes. After the
   last line of the original only the rebuilt types are added, the
   `// Reference: JetBrains.Annotations` line when the header has no blank line for it and, on
   earlier builds of Carbon, the part for the `[OnlinePlayers]` attribute. If a fix would move a
   line, all are discarded and the plugin is compiled as ModFix left it.
6. **The framework compiles the result.** The fixed copy and its report go in `fixed/plugins/`.

The errors the fixer cannot solve stay in the report, and the framework reports them when it
compiles, as without this extension. On Carbon the errors of the compilation as Carbon does it
are the ones that count; those of the compilation as Oxide stay in the report, but do not count
(see [The reports](#the-reports)). The `Carbon check: ...` warnings are notes of the check as
Carbon: they say when an extension could not be prepared for that check, which then uses it as it
is.

### Extensions

At every server start, each extension goes through these steps:

1. **The framework reads the DLL** from disk, into memory. On Carbon every DLL in
   `carbon/extensions` goes through here, not only `Oxide.Ext.*.dll`: Carbon loads them all as
   extensions.
2. **The cache.** If nothing changed since last time, the saved result skips step 3.
3. **The converter rewrites the DLL** with Mono.Cecil, still in memory:
   - it moves to the top level the types an obfuscator nested inside `<Module>`: Mono accepts
     them, .NET 11 refuses the whole file. The private members of `<Module>` become `internal`, so
     that those types can still reach them;
   - it points every reference to a Unity type to the equivalent Ferrite type. A Unity class
     with no twin becomes `System.Object`, and the calls, fields and constructors that use it
     become empty: they return an empty value (`null`, zero). The rest of the extension works,
     those functions do not, and code that uses that empty value can fail;
   - it rebuilds inside the extension Unity's multipart forms, which Ferrite does not have:
     `IMultipartFormSection`, `MultipartFormDataSection`, `MultipartFormFileSection` and the
     `UnityWebRequest` methods that take them, with the same request body as Unity. An extension
     that uses them to send messages or files to a Discord webhook keeps doing it. They are the
     only types rebuilt in extensions: one that uses `WWWForm.AddBinaryData` cannot be fixed;
   - it moves the .NET library types that live in another assembly on .NET 11;
   - it calls the conversion operators, such as those of `float2` and `float3`, on the type that
     declares them in Ferrite, and fixes the Unity types named in attributes;
   - it removes from the JSON settings the converters only Oxide for Unity has, such as
     `HashSetConverter`: the Newtonsoft of Ferrite handles those types by itself;
   - it aligns the versions of the references to Oxide and to the game with the server's;
   - it follows the changes of the game: `EncryptedValue<T>` no longer exists, and `userID` is
     read as the `ulong` it is; properties that became fields, such as `BasePlayer.eyes` and
     `BaseNetworkable.prefabID`, are read and written as fields. Only when the server no longer has
     the old member;
   - it adds `IgnoresAccessChecksTo` for every assembly whose non-public types or members the
     extension uses: it was compiled against publicized assemblies, such as Assembly-CSharp, and
     .NET 11 enforces the access rules;
   - it avoids what Carbon refuses or drops. These fixes are made on Oxide too, where they change
     nothing, so that the result is the same file as the converter's:
     - overrides of protected game members become public, because Carbon makes those members
       public (`Derived method ... cannot reduce access`);
     - default values of .NET enums, such as
       `StringComparison comparison = StringComparison.OrdinalIgnoreCase`, move to an overload that
       passes the same value (`Failed to resolve System.StringComparison`);
     - `AddCovalenceCommand` and `AddUniversalCommand` are called on `CSPlugin`, where both
       frameworks find them (`Method not found: ... Plugin.AddCovalenceCommand`);
     - the explicit override entries that name `HandleAddedToManager` or
       `HandleRemovedFromManager`, which Carbon has only in `RustPlugin`, are removed
       (`Method not found: ... CSPlugin.HandleAddedToManager`): the method overrides by name
       anyway;
     - handlers are added to Oxide's events, such as `Plugin.OnRemovedFromManager`, through a
       helper that does not name the event's type, which Carbon cannot load
       (``Could not load type 'Oxide.Core.Event`2'``);
     - libraries are registered (`ExtensionManager.RegisterLibrary`) through a helper: on Oxide it
       calls `RegisterLibrary`; on Carbon, which drops those calls, it puts the library where
       `GetLibrary` looks for it;
   - it checks that every reference left resolves on Ferrite, Oxide (on Carbon
     [Oxide for Ferrite's assemblies](#oxide-for-ferrites-assemblies-on-carbon)), the other
     extensions, .NET 11 and, on Carbon, Carbon's assemblies. If something does not resolve, or a
     Unity type cannot be pointed elsewhere (a struct with no twin, a type used as a base class or
     interface, several possible twins, a twin of another kind, a missing method passed as a
     delegate), the DLL is not changed and goes to ModFix as it is; the report says why.

   To know what each Unity type was, it needs the Unity assemblies (see
   [Unity assemblies for extensions](#unity-assemblies-for-extensions)).
4. **On Carbon, Carbon's conversion.** Carbon converts Oxide extensions with a converter of its
   own. After it, FerritePort completes it where Carbon leaves references that do not resolve on
   Ferrite:
   - the types written in attributes, such as the named arguments of
     `[JsonProperty(NullValueHandling = ...)]`, which still point to `Oxide.References`;
   - the nested types that keep Oxide's namespace, such as Oxide's event types used for something
     other than adding a handler;
   - the fields used through the class that inherits them, such as `lang` of `RustPlugin`.

   When Carbon does not find a .NET assembly while it rewrites an extension
   (`Failed to resolve System.StringComparison`), FerritePort gives it the one in .NET's own folder.

   An extension step 3 could not fix still gets its libraries: before Carbon's conversion,
   FerritePort points its `RegisterLibrary` calls to a method of its own, in memory, which
   registers them with Carbon.

   The log says what was completed for each extension. On Carbon `Oxide.Ext.CarbonAliases` is not
   needed: Carbon has those types already, and with that extension they would be there twice
   (error CS0433).

   Only this extension completes Carbon's conversion, on the server. rust-ferrite-port's scripts
   cannot: they work before Carbon converts the extension, and the file they write must work on
   Oxide too. Everything in step 3, libraries and event handlers included, is instead in the
   converted file already. So, if you convert an extension by hand with the script:

   - on Oxide it works;
   - on Carbon it works too, unless the extension has one of the three cases above. Then it gives
     the errors of the table [Common errors on the server](#common-errors-on-the-server)
     (`'NullValueHandling' property specified was not found`,
     ``Could not load type 'Oxide.Core.Event`2'``, `Field not found: ... lang`), unless this
     extension is on the server too.

   Plugins converted by hand are fine on both: the script also checks them as Carbon compiles
   them.
5. **The framework runs ModFix** on the result, which accepts it, fixes it further or refuses it.
   The verdict goes in the [status](#the-status). ModFix alone refuses many extensions, and an
   extension it refuses is not loaded. Coming first, this extension hands it a DLL it can accept.
6. **On Oxide, the temporary name, when needed.** Only at the first start, for the extensions to
   rescue (see [Temporary names on Oxide](#temporary-names-on-oxide)).
7. **The framework loads the extension.** The copy fixed by the engines and the report go in
   `fixed/extensions/`: on Oxide it goes straight to ModFix, on Carbon to Carbon's converter first
   and then to ModFix. What is completed after Carbon's conversion stays in memory only. On Oxide
   the loaded one also goes in `loaded/`.

#### The compiler and the loaded copies

This step is needed on Oxide only. Carbon compiles plugins against the extensions as it loaded
them, already fixed.

To compile a plugin that uses an extension, the compiler must know the extension's types, and to
know them it reads its file. Oxide points it to the one in `oxide/extensions`, the original,
written for Unity.

If the extension uses, for example, a type tied to `Image.Type` of `UnityEngine.UI`, the compiler
looks for `UnityEngine.UI`. Ferrite has none, and the plugin does not compile:

```
The type 'Image.Type' is defined in an assembly that is not referenced. You must add a reference to assembly 'UnityEngine.UI'
```

Yet the fixed extension runs in memory, where that type already points to its Ferrite twin.
Server and compiler would look at two different versions of the same extension. So:

1. when Oxide loads an extension, this extension saves the version actually loaded (after the
   fixes and after ModFix) in `oxide/data/FerritePort/loaded/Oxide.Ext.MyExtension.dll`;
2. when the compiler asks Oxide where to find `Oxide.Ext.MyExtension.dll`, the answer becomes
   that copy, instead of the file in `oxide/extensions`;
3. the compiler reads the Ferrite types, and the plugin compiles.

What stays as it is:

- the original file in `oxide/extensions` is not touched;
- an extension nobody had to change has no copy in `loaded/`: the compiler reads the original;
- if `loaded/` is deleted while the server runs, the copy is written again at the next
  compilation, because the extension also keeps it in memory;
- if the copy cannot be written, the log says so and plugins compile against the original, with
  the error above.

The copy also serves the rescue of the first start: an extension loaded under the temporary name
has no file with that name in `oxide/extensions`, and the compiler finds it only in `loaded/`.

### Load order

Neither Oxide nor Carbon has a load order between extensions: they load them in the order the
file system lists them, which is alphabetical on Windows and not on Linux. Both, though, load a
folder of their own first. To come before the other extensions, FerritePort installs itself
there:

| | Oxide | Carbon |
|---|---|---|
| Where you put it | `oxide/extensions` | `carbon/extensions` |
| Where it installs itself at the first start | Oxide's own folder, the one of `Oxide.Core.dll` (`oxide/.oxide` on many hosts) | `carbon/managed/packages` |
| From the next start | loaded before every other extension | loaded as a package, before every extension and plugin |

The log says it. On Oxide:

```
[FerritePort] Installed oxide/.oxide/Oxide.Ext.FerritePort.dll and removed it from oxide/extensions: from the next start it loads before every other extension
```

On Carbon:

```
[FerritePort] Installed carbon/managed/packages/Carbon.Ext.FerritePort.dll and removed it from carbon/extensions: from the next start it loads before every extension and plugin
```

If the move fails, for example because the folder is not writable, the log says so and the
extension keeps loading from the extensions folder. The rescue of the first start then repeats
at every start: make the folder writable, or copy the DLL there yourself.

On Oxide, also:

- Oxide's updates extract their files over its folder and leave the others alone: the extension
  stays where it is;
- Oxide warns at every start that an extension in its folder should be moved to
  `oxide/extensions`; for this one the advice does not apply, and the extension hides that line;
- if the DLL is loaded from a folder that is neither `oxide/extensions` nor Oxide's folder, it
  does not move: the log says to put it in `oxide/extensions`.

#### The first start

At that first start some extensions can be loaded before FerritePort, without its fixes. No
restart is needed:

- Those that failed to load are loaded again at once, fixed. Plugins compile against them, and
  the file on disk is not touched. On Oxide, for that start only, they have a temporary name (see
  [Temporary names on Oxide](#temporary-names-on-oxide)); on Carbon they keep their name.
- Those that loaded keep running as the framework left them until the next start, when they are
  fixed like the others. Plugins compile against them all the same. They do not show in
  `status.txt` for that start; on Carbon the log says so
  (`Oxide.Ext.MyExtension.dll was loaded before FerritePort started: it runs without the fixes until the next start`).
- These are not rescued at once, but fixed at the next start:
  - an extension that loaded and then failed while its code started, because that code may have
    acted on the server already;
  - an extension that cannot even be read.

  The log says so for each one. Carbon does not tell an extension that failed while starting from
  one that loaded, so there the first has the same line as those that loaded.
- On Carbon, once all plugins are loaded, those that did not compile before FerritePort started
  are compiled again, fixed.

#### What the user does

| Situation | What the user does | Result |
|---|---|---|
| First install | puts the DLL in `oxide/extensions` or `carbon/extensions` and starts | it works at once, no restart, except the few extensions listed above, fixed from the next start |
| Later starts | nothing | FerritePort starts first |
| FerritePort update | puts the new DLL in the same folder | on Oxide, the same round as the first start: rescue, then the copy in Oxide's folder is replaced. On Carbon it takes two starts: the first one replaces the DLL in `carbon/managed/packages` (the log says `Updated ...`) while the previous version still runs, the second one runs the new version |
| A framework update removes the installed DLL | puts the DLL in the extensions folder again | the same round as the first start, no restart |

On Windows the order is alphabetical, so at the first start the DLL comes after the extensions
whose name starts with an earlier letter: the rescue and then the install kick in.

#### Temporary names on Oxide

On Oxide an extension rescued at the first start loads, for that start only, under a temporary
name. Carbon does not need it: it loads the failed extensions again under their own name.

| | First start | From the second start |
|---|---|---|
| File in `oxide/extensions` | `Oxide.Ext.MyExtension.dll`, never touched | `Oxide.Ext.MyExtension.dll`, never touched |
| Assembly name in memory | `FerritePort.Oxide.Ext.MyExtension` | `Oxide.Ext.MyExtension` |
| Copy in `fixed/extensions/` | `Oxide.Ext.MyExtension.dll` | `Oxide.Ext.MyExtension.dll` |
| Copy in `loaded/` | `FerritePort.Oxide.Ext.MyExtension.dll` | `Oxide.Ext.MyExtension.dll` (the old one is deleted) |
| Name in Oxide's commands and log | `MyExtension` | `MyExtension` |

The name Oxide shows never changes, because the extension declares it itself and it does not
depend on the assembly name. .NET's block on a name lives only in the process memory, so it is
gone at shutdown. At the restart the extension loads already fixed under its own name, and the
temporary name shows up nowhere any more.

At that first start the fixes of the plugins that use the extension can differ too: Oxide makes
public the members of the assemblies whose name does not start with `Oxide`, so those of
`FerritePort.Oxide.Ext.MyExtension` too, and a plugin may need a few more fixes. From the second
start the fixes are the usual ones again.

#### Start by start

| Start | What happens |
|---|---|
| **First** (the DLL is in the extensions folder) | Some extensions load before FerritePort, without its fixes. Those that fail are loaded again at once, fixed (on Oxide under the temporary name `FerritePort.Oxide.Ext.MyExtension`). Those that load run as the framework left them. FerritePort installs itself. Plugins are fixed; on Carbon, those that had already compiled before FerritePort started are fixed from the second start. |
| **Second** | FerritePort loads first. All extensions are fixed and load under their own name. Plugins are fixed once more, because the extensions they compile against changed. On Oxide, the temporary names disappear from `loaded/`. |
| **From the third** | If nothing changed, extensions and plugins come from the cache. |
| **FerritePort update** (new DLL in the extensions folder) | On Oxide, like a first start: the copy in `oxide/extensions` loads late, so the rescue under a temporary name and the extensions running without the fixes come back. Everything is fixed again, because the version changed, and from the next start everything is back as at the second start. On Carbon the start after the copy only installs the new version, and the previous one still runs: start the server once more, and the new version runs and fixes everything again. |
| **New extension added** | It loads after FerritePort and is fixed at once. The other extensions and the plugins are fixed again too, because they depend on the extensions present. |

#### Why it works this way

- **Why the install.** The rescue of the first start is a safety net: it loads a second time an
  extension that already failed. Better not to use it at every start. Installed in the folder
  the framework loads first, FerritePort starts first, and from the second start everything loads
  once.
- **Why the extensions already loaded stay as they are until the restart.** The framework loaded
  them before FerritePort could step in, and a loaded extension cannot be unloaded. On Oxide
  their result is computed again in `loaded/`, though, so that plugins compile against what
  actually runs.
- **Why plugins lose nothing.** Plugins are compiled in memory at every start. Configuration and
  data are tied to the plugin's name, not to the extension's, so they stay where they are.
- **Why a temporary name, on Oxide.** An extension that uses Unity types, loaded without fixes,
  fails: those types do not exist on Ferrite. .NET remembers the failure for that name until the
  server stops, in the context where Oxide loads extensions. Every new attempt under the same name
  fails at once, even with the fixed file. Under another name .NET treats it as a new assembly,
  and the load succeeds.
- **Why a prefix, on Oxide.** For a plugin that uses `Oxide.Ext.MyExtension`, Oxide's compiler
  looks for an extension loaded under that name. A name like `Oxide.Ext.MyExtension.FerritePort`
  would look like another extension, `MyExtension.FerritePort`, which is not loaded, and Oxide
  would drop the plugin. `FerritePort.Oxide.Ext.MyExtension` does not start with `Oxide.Ext.`:
  Oxide keeps seeing the extension under its usual name, and plugins compile against the copy in
  `loaded/`.
- **Why for one start only.** At the restart FerritePort loads first: the extension arrives
  already fixed at the first attempt, and there is no failure to work around.
- **Why the old copies in `loaded/` are deleted, on Oxide.** The compiler uses only those of the
  current start, so the others would only take room. Besides, the plugin cache depends on that
  folder: keeping it clean avoids needless fixes.

## Oxide and Carbon

FerritePort is 100% compatible with both frameworks and works the same way on both: the same
fixes, the same engines, the same configuration, the same status, the same cache, with one DLL
each (see [Why two DLLs](#why-two-dlls)). Only the names and the folders change:

| | Oxide | Carbon |
|---|---|---|
| The DLL | `Oxide.Ext.FerritePort.dll` | `Carbon.Ext.FerritePort.dll` |
| Where to put it | `oxide/extensions` | `carbon/extensions` |
| Where it installs itself | Oxide's own folder (`oxide/.oxide` on many hosts) | `carbon/managed/packages` |
| Original plugins and extensions | `oxide/plugins`, `oxide/extensions` | `carbon/plugins`, `carbon/extensions` |
| Configuration | `oxide/config/FerritePort.json` | `carbon/configs/FerritePort.json` |
| Log | `oxide/logs/FerritePort/` | `carbon/logs/FerritePort/` |
| Status, fixed copies, cache | `oxide/data/FerritePort/` | `carbon/data/FerritePort/` |
| Reloading a plugin | `oxide.reload MyPlugin` | `c.reload MyPlugin` |
| `ferriteport.status` | server console, RCON, admins also in chat | server console, RCON, an owner's F1 console (auth level 2) |
| Extra folders in `data/FerritePort` | `loaded/` (see [The compiler and the loaded copies](#the-compiler-and-the-loaded-copies)) | `oxide/` (see [Oxide for Ferrite's assemblies on Carbon](#oxide-for-ferrites-assemblies-on-carbon)) |
| Extensions that update themselves | they write into Oxide's folder: FerritePort moves them into `oxide/extensions` | they already write into `carbon/extensions`: nothing to do |

In the rest of this README, the paths without the framework's folder in front, such as
`data/FerritePort`, `logs/FerritePort` or `config/FerritePort.json`, are in `oxide/` on Oxide and
in `carbon/` on Carbon, with the configuration in `carbon/configs`. The examples of log and
status come from Oxide: on Carbon they are the same, with `carbon/`, `configs/` and `Carbon`
instead of `oxide/`, `config/` and `Oxide`.

ModFix, Ferrite's official fixer, works the same way on both too. Oxide and Carbon run it on every
plugin and on every extension, and it makes the same fixes: neither of them limits it. So what it
leaves undone is the same on both, and FerritePort fixes it in the same way.

### Carbon's current build and the earlier ones

The current build of Carbon for Ferrite is the `edge_ferrite_build` release. The earlier ones came
from the `ferrite_new_engine_build` release, which no longer exists: only a server that was never
updated still has one. Carbon now provides by itself some things that were missing before.
FerritePort looks at the Carbon it finds on the server, so it fixes only what that build needs:

| In the plugin | Earlier builds of Carbon | Current build of Carbon |
|---|---|---|
| `IsSteamId()` | does not compile: replaced with a copy rebuilt in the plugin | works: left as it is |
| `userID.Get()`, `EncryptedValue<T>` | missing: removed | present: left as they are |
| `[OnlinePlayers]` | missing: the attribute and the hooks that fill the field are added | present, and Carbon fills the field by itself: left as it is |
| `JetBrains.Annotations` | only for the plugins that name it: added to those that use it | given to every plugin: the `// Reference:` line is added all the same, and changes nothing |
| `Bitmap`, `Graphics`, ... of `System.Drawing` | missing: rebuilt in the plugin | present, but on Linux they compile and then fail when the plugin runs: rebuilt all the same |

After an update of Carbon there is nothing to do for the plugins: each one is fixed again from the
original (see [When the cache holds](#when-the-cache-holds)).

> **Carbon's current build needs FerritePort v1.2.0 or later.** Carbon changed the method that
> runs ModFix on plugins, and FerritePort v1.1.1 and earlier no longer find it: the log says
> `This Carbon has no FerriteCompilation.Fix: plugins are not fixed`. After copying the new DLL,
> start the server twice: at the first start the old version still runs and writes that line once
> more, from the second one the new version fixes the plugins.

### Why two DLLs

A single DLL, for both frameworks, cannot work:

- **Each framework reads every type of the DLL it loads.** A DLL that cited both Oxide and Carbon
  would fail on an Oxide server, where Carbon's types are missing, and on a Carbon server for
  Oxide's types. It would load on neither.
- **The point where FerritePort hooks in is different.** On Oxide it is an Oxide extension, and it
  works inside Oxide's loader: extensions before ModFix, plugins after ModFix, the compiler reading
  the loaded copies. On Carbon it is a Carbon package and extension, and it works inside Carbon's
  loader: extensions before and after its converter, and before ModFix, plugins after ModFix and
  before the compilation.
- **On Carbon, a DLL that cites Oxide's assemblies is taken for an Oxide extension** and goes
  through Carbon's converter. That is why `Carbon.Ext.FerritePort.dll` cites no Oxide assembly:
  those the engines need it downloads apart and uses as references only (see
  [Oxide for Ferrite's assemblies on Carbon](#oxide-for-ferrites-assemblies-on-carbon)).
- **Oxide loads from `oxide/extensions` only the files named `Oxide.*.dll`.** The name
  `Carbon.Ext.FerritePort.dll` stays out of Oxide, and tells at a glance which framework it is
  for.

So the two DLLs cannot be swapped: use the one of the framework installed. On an Oxide server,
`Carbon.Ext.FerritePort.dll` is ignored; on a Carbon server, `Oxide.Ext.FerritePort.dll` does not
work.

### How they are built

- **They come from the same sources, built twice:** once with the code that hooks into Oxide,
  once with the code that hooks into Carbon (see [Building](#building)). Everything else is the
  same in the two DLLs: rust-ferrite-port's engines, the fixes, the cache, the status, the
  configuration, the downloads, the restoring of deleted files.
- **Every release holds both**, with the same version and the same engines.
- **The names never change between versions.** The installed copy and a new one put in the
  extensions folder must be the same extension to the framework: that is how an update replaces
  the installed version.

### Where they install themselves

Both go in their framework's extensions folder, and at the first start they move themselves where
the framework loads them first:

- `Oxide.Ext.FerritePort.dll` moves into Oxide's own folder, the one of `Oxide.Core.dll`
  (`oxide/.oxide` on many hosts). Oxide loads the extensions in that folder before those in
  `oxide/extensions`.
- Unlike Oxide, `Carbon.Ext.FerritePort.dll` does not go in a `.oxide` folder: it moves into
  `carbon/managed/packages`, the packages folder, which Carbon loads before every extension and
  every plugin. There the DLL is no longer an extension but a Carbon package, and it starts before
  everything it has to fix.

On Oxide, FerritePort must be the only extension in Oxide's folder. Some extensions update
themselves while the server runs, and write their new version into the "extensions folder" Oxide
gives them: on Unity that was the right one, on Oxide for Ferrite it is Oxide's own folder. At the
next start Oxide would find two copies of the same extension and refuse one, with the plugins that
need it. So FerritePort moves into `oxide/extensions` every `Oxide.Ext.*.dll` it finds in Oxide's
folder, over the copy there, at the start and every 30 seconds, and says so in the log. If it is a
new version that arrived while the server runs, a warning in the console asks to restart the
server: until then the loaded copy stays in use. On Carbon that folder is `carbon/extensions`, and
the problem does not arise.

How this happens, start by start, is in [Load order](#load-order).

## Requirements

- A Rust dedicated server on Ferrite (the `new-engine` branch), Windows or Linux.
- Oxide for Ferrite or Carbon for Ferrite installed on it, with the FerritePort DLL for that
  framework. Keep the framework up to date: for Carbon, the current build is the
  `edge_ferrite_build` release (see
  [Carbon's current build and the earlier ones](#carbons-current-build-and-the-earlier-ones)).
- For extensions that use Unity types: the Unity assemblies, which the extension downloads by
  itself, see [Unity assemblies for extensions](#unity-assemblies-for-extensions).

Everything else the extension uses (Roslyn, Mono.Cecil, Harmony, ModFix) is already on a Ferrite
server. On Carbon the extension also downloads by itself
[Oxide for Ferrite's assemblies](#oxide-for-ferrites-assemblies-on-carbon), which the engines
need.

## Installation

1. Download from the [latest release](https://github.com/scalbox/Oxide.Ext.FerritePort/releases/latest)
   the DLL of your framework: `Oxide.Ext.FerritePort.dll` for Oxide, `Carbon.Ext.FerritePort.dll`
   for Carbon.
2. Copy it into the extensions folder of the server, `oxide/extensions` or `carbon/extensions`. At
   its first start it moves itself: on Oxide into Oxide's own folder (`oxide/.oxide` on many
   hosts), on Carbon into `carbon/managed/packages` (see
   [Where they install themselves](#where-they-install-themselves)).
3. Copy the original plugins into the plugins folder (`oxide/plugins` or `carbon/plugins`) and the
   original extensions into the extensions folder, as they are.
4. Start the server, or restart it.

### What you see at the first start

The first start takes a little longer: it waits for the download of the Unity assemblies, if an
extension uses Unity types (otherwise they are downloaded in the background), and on Carbon for
that of [Oxide for Ferrite's assemblies](#oxide-for-ferrites-assemblies-on-carbon). The next starts
do not need it.

In the log, in order:

1. the version:
   ```
   [FerritePort] Version 1.2.0, engines of rust-ferrite-port v1.2.6
   ```
2. the downloads, when needed: on Carbon `Downloading Oxide for Ferrite's assemblies into
   data/FerritePort/oxide ...`, then `Downloading the Unity assemblies from Steam ...`;
3. the rescued extensions, if any, each followed by its fixes (see
   [The first start](#the-first-start)):
   ```
   [FerritePort] Oxide.Ext.MyExtension.dll was not loaded before FerritePort started: loading it again with the fixes, as FerritePort.Oxide.Ext.MyExtension until the next start
   ```
   on Carbon the line ends at `with the fixes`;
4. the move:
   ```
   [FerritePort] Installed carbon/managed/packages/Carbon.Ext.FerritePort.dll and removed it from carbon/extensions: from the next start it loads before every extension and plugin
   ```
   on Oxide, `Installed oxide/.oxide/Oxide.Ext.FerritePort.dll ...`;
5. the `[FerritePort]` lines with the fixes of the other extensions and of every plugin; on
   Carbon, after the plugins, also
   `MyPlugin.cs failed to compile before FerritePort started: compiling it again with the fixes`.

**At the second start** FerritePort starts first, from the folder it installed itself in: no
`Installed` line, no rescues. To check how each file did, see the [status](#the-status):
`data/FerritePort/status.txt`, or the `ferriteport.status` command.

## Removal

**Stop the server first.** While it runs, the extension puts back its deleted folders every 30
seconds (see [When something is deleted](#when-something-is-deleted)).

### Removing the extension

The DLL can be in two places, even both at once:

| When it is there | Oxide | Carbon |
|---|---|---|
| after the first start: the extension moved there | Oxide's own folder, the one of `Oxide.Core.dll` (`oxide/.oxide` on many hosts) | `carbon/managed/packages` |
| if the server has not started since you put it there, or if the install failed | `oxide/extensions` | `carbon/extensions` |

Delete it from both. The log says where it installed itself, in the `Installed ...` line of the
first start, or `Updated ...` after an update. On Linux the folders that start with a dot, such
as `.oxide`, are hidden: `ls -a` shows them. If a `.dll.new` file is left next to the installed
DLL by an interrupted copy, delete that too.

### Removing its files too

The extension writes in three places only, all under its own name:

| Oxide | Carbon | Content |
|---|---|---|
| `oxide/config/FerritePort.json` | `carbon/configs/FerritePort.json` | the options |
| `oxide/logs/FerritePort/` | `carbon/logs/FerritePort/` | the logs |
| `oxide/data/FerritePort/` | `carbon/data/FerritePort/` | the status, the fixed copies, the cache, the Unity assemblies, DepotDownloader; on Carbon Oxide for Ferrite's assemblies; on Oxide the loaded copies; working files |

It registers no permissions and no language files in the framework. Outside those folders it only
moves its own DLL and, on Oxide, the extensions that updated themselves into Oxide's folder. To
keep the fixed copies as a reference, for example to port a plugin by hand, first copy
`data/FerritePort/fixed/` somewhere else.

On Linux, from the server's folder:

```bash
# Oxide: the extension, in both places, and its files
rm -f oxide/.oxide/Oxide.Ext.FerritePort.dll oxide/extensions/Oxide.Ext.FerritePort.dll
rm -rf oxide/config/FerritePort.json oxide/logs/FerritePort oxide/data/FerritePort

# Carbon: the extension, in both places, and its files
rm -f carbon/managed/packages/Carbon.Ext.FerritePort.dll carbon/extensions/Carbon.Ext.FerritePort.dll
rm -rf carbon/configs/FerritePort.json carbon/logs/FerritePort carbon/data/FerritePort
```

On Windows, in PowerShell:

```powershell
# Oxide: the extension, in both places, and its files
Remove-Item D:\Servers\Ferrite\oxide\.oxide\Oxide.Ext.FerritePort.dll, D:\Servers\Ferrite\oxide\extensions\Oxide.Ext.FerritePort.dll -ErrorAction SilentlyContinue
Remove-Item D:\Servers\Ferrite\oxide\config\FerritePort.json, D:\Servers\Ferrite\oxide\logs\FerritePort, D:\Servers\Ferrite\oxide\data\FerritePort -Recurse -ErrorAction SilentlyContinue

# Carbon: the extension, in both places, and its files
Remove-Item D:\Servers\Ferrite\carbon\managed\packages\Carbon.Ext.FerritePort.dll, D:\Servers\Ferrite\carbon\extensions\Carbon.Ext.FerritePort.dll -ErrorAction SilentlyContinue
Remove-Item D:\Servers\Ferrite\carbon\configs\FerritePort.json, D:\Servers\Ferrite\carbon\logs\FerritePort, D:\Servers\Ferrite\carbon\data\FerritePort -Recurse -ErrorAction SilentlyContinue
```

If Oxide's folder on your server is not `oxide/.oxide`, use yours.

### After the removal

The originals in the plugins and extensions folders were never changed, so there is nothing to
restore. At the next start the framework loads them as if the extension had never been there.
The plugins and extensions that needed its fixes fail again as before: they do not compile, or
ModFix refuses them.

The plugins' configuration and data do not depend on this extension and stay where they are.

To leave only some files alone, without removing the extension, put them in the ignore lists of
the [configuration](#configuration).

## Unity assemblies for extensions

### What they are for

To redirect an extension, the engine must know what each Unity type it uses was: a class, a
struct, an enum, with which members. Ferrite has no Unity assemblies, so the extension gets them,
as rust-ferrite-port's converters do.

The extensions that need them are those that use Unity types, with references to `UnityEngine.*`
or `Unity.*`, and those that use a type only Oxide for Unity has, such as `HashSetConverter`. The
other extensions are fixed all the same, and plugins never need them.

### Automatic download

It is on by default (`"DownloadUnityAssemblies": true`). The extension downloads:

- the `RustDedicated_Data/Managed` assemblies of the Unity version of Rust (the `public` branch of
  the dedicated server on Steam), through [DepotDownloader](https://github.com/SteamRE/DepotDownloader),
  with anonymous access: only those assemblies, not the whole server;
- Oxide for Unity on top of them, from downloads.oxidemod.com: many extensions use its types.

They go in `data/FerritePort/unity`. DepotDownloader itself is downloaded once, from its GitHub
release, into `data/FerritePort/tools`, and checked against the hash GitHub publishes; when GitHub
publishes none, the log says so and DepotDownloader is used unverified. To get a newer one, delete
`data/FerritePort/tools`.

| Situation | What happens |
|---|---|
| Missing, and an extension references `UnityEngine.*` or `Unity.*` | downloaded at once: the start waits, only this once, and the log says why; DepotDownloader gets 15 minutes at most, past which the download counts as failed |
| Missing, and no extension references them | downloaded in the background, ready for later; an extension that needs only a type of Oxide for Unity is fixed from the next start |
| Present | after the start, a check in the background fetches only the files that changed on Steam: on Oxide once all the extensions are loaded, on Carbon once the server has started |
| Deleted while the server runs | downloaded again in the background |
| Download failed (no network, Steam down) | a warning; those already there are used, and when there are none the extensions that need them go to ModFix as they are; tried again at the next start, where an update that stopped halfway is completed |

In the background DepotDownloader gets 60 minutes at most.

When they change, the [fix cache](#the-fix-cache) notices and every extension is fixed again at
its next load. For those that do not need them the result does not change. The Unity
assemblies are not part of the release: they belong to Unity and Facepunch, and every server
downloads them from Steam itself.

### Adding them by hand

When the server cannot download from Steam (blocked network, a host that does not let programs
run), or to provide them yourself:

1. In the [configuration](#configuration), set `"DownloadUnityAssemblies": false`. With the
   download on, the first check would download Steam's anyway, and those take precedence.
2. Copy all the `RustDedicated_Data/Managed` assemblies of a Unity-based Rust server, with Oxide
   for Unity installed, into `data/FerritePort/unity`: straight into the folder, no subfolders.
   If `data/FerritePort/unity` holds `RustDedicated_Data` from an earlier download, delete it
   first: while it is there, it is used instead.
3. Restart the server: the extensions that use Unity types are fixed with these assemblies.

The extension sees them as present when it finds `UnityEngine.CoreModule.dll`. rust-ferrite-port's
converters download the same assemblies into
`porting/sdk/oxide-unity-linux/RustDedicated_Data/Managed`: they can be copied from there too.

### Without Unity assemblies

When they are missing and the download is off, the log says which extensions cannot be fixed:

```
[FerritePort] No Unity assemblies in data/FerritePort/unity, and their download is off in config/FerritePort.json: Oxide.Ext.MyExtension.dll cannot be fixed
```

Those extensions go to ModFix as they are, as without this extension. Plugins and the other
extensions are fixed all the same.

## Oxide for Ferrite's assemblies on Carbon

The engines read Oxide's assemblies, as the converters do: the extensions to fix are built
against them, and plugins are checked with Oxide's publicizer. On Oxide they are on the server
already. On Carbon the extension downloads them from downloads.oxidemod.com into
`carbon/data/FerritePort/oxide`. It does so at a start when they are missing, usually the first
one only: the start waits for the download. After the server has started it downloads them again
in the background and replaces only the files that changed.

With them comes `oxide/bin`: the DLLs Oxide's package puts over Steam's, such as Assembly-CSharp
with Oxide's hooks. Plugins are checked against these, as on an Oxide server.

They serve as references only: Oxide is neither installed nor loaded, except its publicizer,
which runs isolated from the rest of the server. The status has an
`Oxide for Ferrite's assemblies:` line. If the download fails and they are not there yet, plugins
go on to Carbon as they are, and extensions that use Oxide types cannot be fixed and go on as
they are. The download is tried again once the server has started: if it succeeds, plugins loaded
from then on are fixed, and the others at their next load. Otherwise it is tried again at the next
start. This download has no option to turn it off: without it no plugin can be fixed on Carbon.

**What the publicizer is for.** Plugins often use members of the game that are not public:
`private` or `internal` fields and methods of Assembly-CSharp. Oxide compiles them against copies
of the game assemblies that are "publicized": its publicizer, `Oxide.Publicize`, rewrites those
copies making every type and member public, so the compiler accepts the plugin. The plugin fixer
compiles each plugin as Oxide does, so it needs the same copies, made by the same publicizer:
otherwise it would report as errors accesses to non-public members that are fine on the server.
On Oxide the publicizer is on the server already; on Carbon, which uses a publicizer of its own
for the compilation as Carbon, Oxide's comes with Oxide for Ferrite's assemblies. Extensions do
not need it: for them the converter adds `IgnoresAccessChecksTo`.

**Where the publicizer is.** Oxide's publicizer (`Oxide.Publicize.dll`, with the
`Oxide.References.dll` it needs) stays in `carbon/data/FerritePort/oxide`: it is not copied to any
other folder of the server. FerritePort reads it from there and loads it in memory in a context of
its own, which only the engines see; Carbon and the plugins do not see it. This matters, because
Carbon removes `Oxide.References` on purpose: if it were loaded where the whole server sees it,
the extensions with JSON attributes would no longer read their configuration
(`'NullValueHandling' property specified was not found`).

If the log says `Could not load Oxide's publicizer from data/FerritePort/oxide`, plugins are not
fixed: with the server stopped, delete `carbon/data/FerritePort/oxide`, which is downloaded again
at the next start.

## What it writes

### The folders

After the first start, on an Oxide server:

```
oxide/
|-- .oxide/                                   Oxide's own folder, the one of Oxide.Core.dll
|   `-- Oxide.Ext.FerritePort.dll             this extension, moved here at the first start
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
        |       |-- Oxide.Ext.MyExtension.dll       after the engines' fixes
        |       `-- Oxide.Ext.MyExtension.dll.txt
        |-- loaded/                           the extensions as loaded, read by the compiler
        |   `-- Oxide.Ext.MyExtension.dll
        |-- unity/                            the Unity assemblies
        |   |-- RustDedicated_Data/Managed/   those downloaded from Steam
        |   `-- .DepotDownloader/             Steam's manifests, for the updates
        |-- tools/
        |   |-- depotdownloader/              DepotDownloader
        |   `-- unity.filelist.txt            the files to ask Steam for
        |-- cache/                            internal: what each fix depended on
        |   |-- plugins/MyPlugin.cs.json
        |   `-- extensions/Oxide.Ext.MyExtension.dll.json
        `-- temp/                             internal: working files, emptied at every start
```

Oxide's folder is `oxide/.oxide` on many hosts; on others it has another name, and it is always
the one of `Oxide.Core.dll`.

On a Carbon server it is the same, under `carbon/`, with these differences:

```
carbon/
|-- managed/packages/
|   `-- Carbon.Ext.FerritePort.dll            this extension, moved here at the first start
|-- configs/
|   `-- FerritePort.json                      the options
`-- data/
    `-- FerritePort/                          as on Oxide, without loaded/, and also:
        `-- oxide/                            Oxide for Ferrite's assemblies, as references only
            `-- bin/                          the DLLs Oxide puts over Steam's
```

On Oxide the two copies of an extension, in `fixed/` and in `loaded/`, are not the same thing:

- `fixed/extensions/Oxide.Ext.MyExtension.dll` is the extension after this extension's fixes,
  before ModFix: it is the one handed to ModFix;
- `loaded/Oxide.Ext.MyExtension.dll` is the extension after everything: the fixes, ModFix and the
  temporary name if any. It is exactly what runs on the server, and what plugins compile against.

An extension nobody had to change has no copy in `loaded/`: the compiler uses the original.

At the first start, `loaded/` is a little different:

- the extensions rescued at once (see [The first start](#the-first-start)) have the temporary
  name: `FerritePort.Oxide.Ext.MyExtension.dll`;
- the extensions loaded before this one are there with ModFix's result only.

At every start, once all extensions are loaded, the copies not made during that start are deleted.
From the second start the temporary name is gone and `Oxide.Ext.MyExtension.dll` stays, with the
full fixes. The copy of an extension that was removed goes too.

### Every file

Like a plugin, the extension writes in the framework's three folders, each time under its own
name:

| Path | Content |
|---|---|
| `config/FerritePort.json` (on Carbon `configs/`) | The options, see [Configuration](#configuration) |
| `logs/FerritePort/ferriteport_YYYY-MM-DD.txt` | The log of the day: FerritePort's messages, plus the framework's and ModFix's warnings, errors and load lines |
| `data/FerritePort/status.txt` | What happened to every file, see [The status](#the-status) |
| `data/FerritePort/fixed/plugins/MyPlugin.cs` | The plugin as it was compiled, after all the fixes |
| `data/FerritePort/fixed/plugins/MyPlugin.cs.txt` | The report, see [The reports](#the-reports) |
| `data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll` | The extension after the engines' fixes: on Oxide it goes straight to ModFix, on Carbon to Carbon's converter first and then to ModFix |
| `data/FerritePort/fixed/extensions/Oxide.Ext.MyExtension.dll.txt` | The report, see [The reports](#the-reports) |
| `data/FerritePort/loaded/Oxide.Ext.MyExtension.dll` | Oxide only: the extension as Oxide loaded it, after ModFix; plugins compile against it |
| `data/FerritePort/oxide/` | Carbon only: Oxide for Ferrite's assemblies, see [Oxide for Ferrite's assemblies on Carbon](#oxide-for-ferrites-assemblies-on-carbon) |
| `data/FerritePort/unity/` | The Unity assemblies, see [Unity assemblies for extensions](#unity-assemblies-for-extensions) |
| `data/FerritePort/tools/` | DepotDownloader, downloaded with the Unity assemblies |
| `data/FerritePort/cache/` | Internal: what each fix depended on, see [The fix cache](#the-fix-cache) |
| `data/FerritePort/temp/` | Internal: working files, emptied at every start |

In `fixed/` the copy is there only when the file was changed. When it was not (no fix, fixes
discarded, an extension that cannot be fixed) there is only the report, when it has something to
say; a copy and a report left from before are deleted. If the fixer itself stops with an error,
the file goes on as it is, and the log (`Could not fix MyPlugin.cs, it is compiled as it is`) and
the status say so: in that case there is no new report, and the one in `fixed/` may be an old one.

Admins find the options next to those of the plugins, and the log next to the framework's. A wipe
that empties `data` only removes what the extension makes again by itself, while the
configuration, with its ignore lists, stays.

The originals in the plugins and extensions folders are never changed. The files in `fixed/` and
`loaded/` are not backups of them: they are the fixed versions the server actually uses. The only
files the extension moves are its own and, on Oxide, the extensions that updated themselves into
Oxide's folder, see [Load order](#load-order).

In the log, a file fixed with nothing left to check is an info line; a file with approximate
fixes, errors left, neutralized types, calls stubbed, things to check by hand or fixes discarded
(because they would move lines), or an extension that could not be fixed, is a warning. The logs
of the last 7 days are kept; the number is in the [configuration](#configuration).

### When something is deleted

Every 30 seconds the extension checks its files, and puts back what was deleted by hand while the
server runs. Every repair of the config, `data/FerritePort`, `status.txt`, the log and the
downloads is a line in the log.

| Deleted | What happens |
|---|---|
| `config/FerritePort.json` (on Carbon `configs/`) | written again with the options in use; to go back to the defaults, delete it with the server stopped |
| `data/FerritePort`, `status.txt` | made again, and the status written at once; the Unity assemblies, DepotDownloader and, on Carbon, `oxide/` are downloaded again in the background, as in the rows below |
| the day's log file | made again at the next line, or within 30 seconds when no line comes, with a line saying it had been deleted: no line is lost |
| `unity/` | downloaded again in the background, when `DownloadUnityAssemblies` is on |
| `tools/` | DepotDownloader downloaded again in the background, when `DownloadUnityAssemblies` is on |
| `oxide/` (Carbon) | downloaded again in the background, see [Oxide for Ferrite's assemblies on Carbon](#oxide-for-ferrites-assemblies-on-carbon) |
| `fixed/`, `cache/` | made again at each file's next load; the files already loaded keep running. On Carbon the extensions' copies are written again from memory as soon as a plugin needs them |
| `loaded/` (Oxide) | written again when the compiler needs it |
| `temp/` | made again when needed |
| the installed DLL (in Oxide's folder or in `carbon/managed/packages`) | put it in the extensions folder again: it moves itself back at the next start |

A failed download is not tried again every 30 seconds: it waits for the next start. On Carbon,
Oxide for Ferrite's assemblies are also tried again once the server has started.

## Configuration

The file is `oxide/config/FerritePort.json` on Oxide and `carbon/configs/FerritePort.json` on
Carbon, with the same options. It is written with the defaults at the first start:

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
| `DownloadUnityAssemblies` | `true` | `true`: downloads the Unity assemblies from Steam and keeps them up to date. `false`: does not download them; you provide them, see [Adding them by hand](#adding-them-by-hand), or the extensions that need them go to ModFix as they are |
| `LogDays` | `7` | Days of logs kept in `logs/FerritePort`; older ones are deleted at every start. `0` keeps them all |
| `IgnoredPlugins` | `[]` | The plugins the extension leaves alone, by name: `"MyPlugin"` or `"MyPlugin.cs"` |
| `IgnoredExtensions` | `[]` | The extensions the extension leaves alone, by name: `"Oxide.Ext.MyExtension"` or `"Oxide.Ext.MyExtension.dll"`; on Carbon any DLL in `carbon/extensions`, by its name |

A plugin or extension in the ignore lists is left alone completely: no fix, no cache, no status.
The framework and ModFix load it as they would without this extension. The only exception is on
Oxide: an ignored extension found in Oxide's own folder is still moved into `oxide/extensions` (see
[Where they install themselves](#where-they-install-themselves)), because two copies would clash
all the same. Use the lists for files already ported to Ferrite by their authors, or to compare a
file with and without the fixes.

When the ignore lists are not empty, every start lists them in the log:
`Left alone, as config/FerritePort.json says: ...`.

An example:

```json
{
  // Unity assemblies copied by hand into data/FerritePort/unity
  "DownloadUnityAssemblies": false,
  "LogDays": 14,
  "IgnoredPlugins": [ "MyPlugin" ],
  "IgnoredExtensions": [ "Oxide.Ext.MyExtension.dll" ]
}
```

The file is read again whenever it changes, with no restart:

| Change | When it applies |
|---|---|
| `IgnoredPlugins` | at the plugin's next load (`oxide.reload MyPlugin` on Oxide, `c.reload MyPlugin` on Carbon) |
| `IgnoredExtensions` | at the next restart: extensions load only at start |
| `DownloadUnityAssemblies` | within 30 seconds: turned on, it downloads the assemblies if they are missing, unless a download already failed since the start: then at the next restart; the extensions are fixed with them at the next restart |
| `LogDays` | at the next restart |

`//` comments and trailing commas are allowed. If the file is not valid JSON, the extension says
so in the log and uses the defaults until it is fixed, without writing over it. If it is deleted
while the server runs, it is written again with the options in use; to go back to the defaults,
delete it with the server stopped.

## Checking the result

A fix is checked before it is used: a plugin is compiled on Ferrite and must keep its line
numbers, an extension's references must exist on Ferrite. That a file compiles does not prove it
works in game, so the extension also follows what happens to it afterwards.

### What it follows

| Check | Plugins | Extensions |
|---|---|---|
| Fixes applied, errors left | yes | yes |
| Verdict of Ferrite's fixer (ModFix) | it works before the fixes | accepted, or refused with the reason |
| Loaded by Oxide or Carbon | compiled, initialized, loaded | loaded, or why not |
| Errors afterwards | errors in its hooks, its timers and its web request callbacks | errors that name the extension, when this extension changed it |

Oxide and Carbon report most of these things only in their log: the extension reads the log as
it is written and puts each message with its file.

### The status

`data/FerritePort/status.txt` is written again at every start and after every change: a load, a
reload, an error. The `ferriteport.status` command shows the same thing, from the server console,
RCON or an admin: on Oxide also in chat (`/ferriteport.status`), and other players are told it is
reserved; on Carbon from an owner's F1 console (auth level 2).

```
FerritePort 1.2.0 for Oxide, engines of rust-ferrite-port v1.2.6
Server started 2026-12-12 18:28:40, updated 2026-12-12 18:30:00 (times are UTC+00:00)

Needs attention: MyPlugin.cs
Left alone (config/FerritePort.json): MyOtherPlugin
Unity assemblies: present, up to date, checked 2026-12-12 18:29:40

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
    run time:       2026-12-12 18:29:55  2 errors, last: hook OnPlayerConnected: NullReferenceException: Object reference not set to an instance of an object.
```

On Carbon the first line says `for Carbon`, and there is also the `Oxide for Ferrite's assemblies:`
line (see [Oxide for Ferrite's assemblies on Carbon](#oxide-for-ferrites-assemblies-on-carbon)).

Every line has the time of its own event, in the server's local time, as in the day's log, so
each line matches a line of the log: when the file was fixed (or taken from the cache), judged by
ModFix, loaded, and when it raised its last error. A plugin loaded again after the start says
`reloaded`; on Oxide an extension rescued at the first start says `loaded as
FerritePort.Oxide.Ext.MyExtension until the next start`, see
[Temporary names on Oxide](#temporary-names-on-oxide). When the server stops, the
`Server started` line says `stopped` and when, instead of `updated`, and each file keeps how it
did while the server ran: the plugins the framework unloads on its way out are not marked
`unloaded`.

A file just taken in hand says `loading` until the framework says how it went. If it stays so,
the framework reported neither the load nor an error the extension recognises, for example for a
plugin held back because a dependency is missing.

The `Unity assemblies:` line says whether they are there and how the last check went:
`update check after ...` until it runs, then `downloading`, `up to date`, `updated`,
`download failed` with the reason; or `automatic download off`.

For a problem report, `status.txt` and the day's file in `logs/FerritePort` usually tell the whole
story.

A file needs attention when it has approximate fixes, errors left, neutralized types, calls
stubbed or things to check by hand, when its fixes were discarded or it could not be fixed, when
it was refused or not loaded, or when it raised errors after loading.

### The reports

Every file that was fixed, or has something to say, has its report in `fixed/`.

**Plugins** (`fixed/plugins/MyPlugin.cs.txt`), one line per item:

- `Requires X: ...`: the required plugins, and whether they were found;
- `Line N [rule]`, then `- before` and `+ after`: a fix; `(approximate)` when it is approximate;
- `Ferrite's fixer, run again: ...`: the kinds of fixes ModFix made when it ran again (see
  [Plugins](#plugins), step 2), and how many of each;
- `Note:`: what happened to `using Ferrite;`, nothing to check;
- `To check:`: what the fixer saw but cannot fix by itself (reflection lookups, Harmony patches,
  `// Reference:` with no replacement): to check by hand. `Ferrite's fixer says: ...` is a warning
  ModFix gave when it ran again; `ModFix changes discarded: ...` says that what it changed then
  would have moved the lines;
- `Not applied: these fixes would move line numbers.`: the fixes discarded;
- `Error left: line N, column M: CSxxxx ...`: the errors left; on Carbon `line 0` means a line
  Carbon added;
- on Carbon, `Compiled as Oxide would (does not count on Carbon)`: the errors of the compilation
  as Oxide, which do not count.

**Extensions** (`fixed/extensions/Oxide.Ext.MyExtension.dll.txt`): one `--- Title` section per
kind of change: types remapped, types neutralized, calls stubbed, .NET types moved, access to
non-public members, JSON converters removed, attributes, versions, references removed,
conversion operators moved, types un-nested from `<Module>`, calls moved to code rebuilt in the
extension (multipart forms), the members the game simplified (`EncryptedValue` dropped, properties
turned into fields), the fixes for Carbon (overrides made public, default values of .NET enums,
plugin commands, override entries, event handlers, libraries), errors, references not found.

- To check by hand: `Strings that name Unity`, `Resources that look like embedded assemblies` and
  `Default values of .NET enums left as they are`.
- Nothing to check: `Oxide event types still used`. They work on Oxide, and on Carbon FerritePort
  completes them after Carbon's conversion.

### When nothing fixes a file

The log has a warning for it, and its report lists what is left: the errors with their line, or
the types and members that do not exist on Ferrite. If a plugin or an extension still does not
compile or does not work:

- open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) on this repository,
  or message me on Discord: <https://scalbox.com/discord>. Attach `status.txt`, the day's log and
  the report of the file (see [Support and contributing](#support-and-contributing)). If the fix
  belongs in the engines, it is made in
  [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port) and reaches the server with a
  release of this extension;
- or the author of the plugin or extension updates it for Ferrite.

The fixes are the same as those of rust-ferrite-port's converters on the PC. The extensions fixed
on the server were compared with the converters' ones: they are identical, byte for byte. In
plugins two differences are expected: the order of the `using` on a line, and, on Oxide, the
rewrites only Carbon needs, which the converter makes because its file must work on both. Any
other difference is a bug of this extension: open an issue, and describe the lines that differ.

An error after loading does not always come from the fixes: often it is the plugin's own or its
configuration's. To tell, try the same plugin converted with the converter on the PC, or see
whether it gives the same error on a Unity server.

Oxide's warning `Ignored '// Reference: UnityEngine.UnityWebRequestModule' in plugin 'MyPlugin', no
such assembly` is not an error: on Ferrite those types are in `Ferrite.Engine`, which Oxide already
gives every plugin, and the plugin compiles.

If the log says `This Oxide has no ...`, `This Carbon has no ...`,
`This Carbon does not say which extensions it loaded before FerritePort` or
`Carbon has no library cache`, the framework has changed and this version of the extension cannot
find a point to hook into: the part named does not work, the rest does. Update the extension, or
open an issue with the framework's version. With v1.1.1 or earlier on Carbon's current build,
`This Carbon has no FerriteCompilation.Fix: plugins are not fixed` goes away with the update, from
the second start after it.
`shims.json is missing` or `Shim X is missing` mean a damaged DLL: download it again.

## Common errors on the server

These errors showed up in the tests on Oxide and Carbon servers, and the extension fixes them by
itself. If you still see one, check that you have the latest version of the extension, then open
an issue (see [Support and contributing](#support-and-contributing)). The errors that come from the
plugin itself, such as a `NullReferenceException` in one of its hooks, are another matter: see
[When nothing fixes a file](#when-nothing-fixes-a-file).

| Error | Where | Cause | What this extension does |
|---|---|---|---|
| `The type 'Image.Type' is defined in an assembly that is not referenced. You must add a reference to assembly 'UnityEngine.UI'` | Oxide, compiling a plugin | Oxide compiles the plugin against the extension's original file, written for Unity | the compiler gets the loaded copy, see [The compiler and the loaded copies](#the-compiler-and-the-loaded-copies) |
| a plugin with `// Reference: Unity.Mathematics` dropped by Oxide, or compiled by Carbon without that reference | Oxide and Carbon | that assembly does not exist on Ferrite | the line points to the Ferrite assembly with the same types |
| `CS0246: The type or namespace name 'JetBrains' could not be found` | Carbon, compiling a plugin | earlier builds of Carbon give `JetBrains.Annotations` only to the plugins that name it in a `// Reference:` line | it adds that assembly to the plugin that uses it |
| `This Carbon has no FerriteCompilation.Fix: plugins are not fixed` | Carbon, at the start | FerritePort v1.1.1 or earlier on Carbon's current build, which changed the method that runs ModFix on plugins | fixed in v1.2.0: update FerritePort, then start the server twice |
| `The type or namespace name 'OnlinePlayersAttribute' could not be found`, `The type or namespace name 'EncryptedValue<>' could not be found`, `CS7069` on `IsSteamId()` | Carbon, compiling a plugin | earlier builds of Carbon lack them, see [Carbon's current build and the earlier ones](#carbons-current-build-and-the-earlier-ones) | it fixes the plugin for the Carbon on the server |
| `The type name 'Graphics' could not be found in the namespace 'System.Drawing'. This type has been forwarded to assembly 'System.Drawing.Common'` | Oxide, earlier builds of Carbon, compiling a plugin | .NET 11 on Linux has no `System.Drawing.Common` | it rebuilds in the plugin the part plugins use |
| `'Bitmap' is an ambiguous reference between 'FerriteShimsMyPlugin.Bitmap' and 'System.Drawing.Bitmap'` | Carbon, compiling a plugin | Carbon's current build also gives plugins the original types of `System.Drawing.Common` | it writes in the plugin that the rebuilt types are the ones to use |
| `The type initializer for 'Windows.Win32.PInvokeGdiPlus' threw an exception` | Carbon on Linux, when a plugin draws an image | the `System.Drawing.Common` Carbon gives plugins compiles, but does not work on Linux | the plugin uses the rebuilt types |
| `The type or namespace name 'MultipartFormDataSection' could not be found`, or an extension whose messages to a Discord webhook never arrive | Oxide and Carbon | Ferrite does not have Unity's multipart forms | it rebuilds them, in the plugin or in the extension |
| errors on the types of another plugin, for example `CS0246` on a type of `MyOtherPlugin`, in the report | Oxide and Carbon | the plugin requires it with `// Requires: MyOtherPlugin` | it fixes the required plugin along with it, for the check only |
| `CS0433: The type 'SteamInventory' exists in both 'Facepunch.Steamworks.Posix' and 'Facepunch.Steamworks.Win64'`, in the report | Carbon | the server holds the Steam libraries of both systems | the check uses only the one of the server's system |
| hundreds of errors on the types of `Oxide.Ext.CarbonAliases`, in the report, under `Compiled as Oxide would (does not count on Carbon)` | Carbon | the compilation as Oxide lacks that extension, which Carbon does not need | they do not count: only the errors of the compilation as Carbon count |
| ``Could not load type 'Oxide.Core.Event`2' from assembly 'Carbon.Oxide'`` | Carbon, loading an Oxide extension | Carbon's converter leaves Oxide's namespace on nested types | it adds handlers to the events without naming their type, and fixes the other uses after Carbon's conversion |
| `Method not found: 'Void Oxide.Core.Plugins.CSPlugin.HandleAddedToManager(PluginManager)'`, `it has no ICarbonExtension entry point` | Carbon, loading an Oxide extension | the extension names, in an explicit override, a method Carbon has only in `RustPlugin` | it removes the entry: the method overrides by name anyway |
| ``... was not loaded because it uses what this server does not have: EncryptedValue`1 in Assembly-CSharp; BasePlayer.userID ...``, `BasePlayer.get_eyes()`, `BaseNetworkable.get_prefabID()` | Oxide and Carbon, loading an extension | it was compiled before the game dropped `EncryptedValue` and turned some properties into fields | it reads them as the plain values and fields they are now |
| `Field not found: 'Oxide.Plugins.RustPlugin.lang'` | Carbon | the extension uses a field through the class that inherits it | it points the field to the class that declares it |
| `'NullValueHandling' property specified was not found`, `'MemberSerialization' property specified was not found`, or an extension that says it cannot find its files (templates, for example) although they are there | Carbon, when an extension or a plugin reads a JSON | the extension's JSON attributes still name `Oxide.References`, which Carbon removes on purpose | it points them to `Newtonsoft.Json`, and never loads `Oxide.References` where the rest of the server sees it |
| `NullReferenceException` in a plugin that uses an extension's libraries | Carbon | Carbon drops the extension's `RegisterLibrary` calls | it puts the libraries where Carbon's `GetLibrary` looks for them |
| `Derived method ... cannot reduce access` | Carbon, loading an extension | Carbon makes the game's members public, and an override left protected no longer fits | it makes the override public |
| `Failed to resolve System.StringComparison` | Carbon, loading an extension | Carbon cannot rewrite the default value of a .NET enum, because it does not look in .NET's folder | it makes Carbon look there too, and moves the value to an overload |
| `Method not found: ... Plugin.AddCovalenceCommand` | Carbon | some builds of Carbon have those methods in `RustPlugin`, not in `Plugin` | it moves the call to `CSPlugin` |
| in `status.txt`, plugins marked `unloaded` after the server shut down | Oxide and Carbon | the framework unloads every plugin when the server stops | the status keeps how each file did while the server ran |
| `ModFix couldn't check this file, which is compiled as it is` | Oxide and Carbon, compiling a plugin | ModFix stops with an internal error on that source, most often on a `cref` such as `UnityEngine.UI.Image` | it fixes the `cref` and runs ModFix again; in the other cases the plugin gets this extension's fixes all the same. The line stays in the log, because the framework writes it before |
| `MyPlugin.cs: 0 fixes, see ...` in the log, for many plugins | Oxide and Carbon | FerritePort v1.0.0 had only moved `using Ferrite;`, and there was nothing to fix | since v1.1.0 the plugin goes through as it is, with no line in the log |
| at the first start, an extension that does not load | Oxide and Carbon | the framework loaded it before FerritePort, without fixes | it loads it again at once, fixed, see [The first start](#the-first-start) |
| at the first start, a plugin that does not compile before FerritePort starts | Carbon | Carbon compiled it before FerritePort, without fixes | once all plugins are loaded it compiles it again, fixed |
| false errors in a plugin's report after deleting `data/FerritePort/fixed` while the server runs | Carbon | the check read the original extensions, written for Unity | the fixed copies are written again from memory |
| `A different copy of assembly 'Oxide.Ext.MyExtension' is already loaded`, and the plugins that use that extension do not load | Oxide, loading an extension | the extension updated itself and wrote its new version into Oxide's folder, which Oxide loads before `oxide/extensions` | it moves the file into `oxide/extensions` over the copy there, at the start and every 30 seconds; if the extension is already loaded, a warning asks to restart the server |

## The fix cache

### The originals are never touched

The framework reads every plugin and extension from disk and keeps a copy in memory. The
extension fixes that copy, and the framework compiles or loads the result. The files in the
plugins and extensions folders stay as you copied them, byte for byte:

- to update a plugin or extension, replace the original as usual: the new version is fixed from
  scratch;
- to remove this extension, just remove it: at the next start the framework loads the originals
  as if it had never been there.

The result is saved apart, in `data/FerritePort` (see [What it writes](#what-it-writes)):

- in `fixed/`, the fixed copy of each file, with its `.txt` report;
- on Oxide, in `loaded/`, the extensions as Oxide loaded them, for the compiler;
- in `cache/`, what each fix depended on.

A file that needs no fix has no copy in `fixed/`: the framework uses the original.

Do not edit the copies in `fixed/`: they are not meant for that. A copy that no longer matches the
saved one is discarded, and the file is fixed again from the original. To change a plugin, edit
the original in the plugins folder.

### When a file is fixed

At the moment the framework loads it, never at another time:

| File | When |
|---|---|
| Plugin | every time the framework compiles it: at server start, when the `.cs` changes on disk (Oxide and Carbon reload it by themselves), with `oxide.reload MyPlugin` or `oxide.load MyPlugin` on Oxide, `c.reload MyPlugin` or `c.load MyPlugin` on Carbon |
| Extension | at server start: Oxide and Carbon load extensions only then |

Each time, before fixing, the extension looks in the cache.

### When the cache holds

Fixing takes time: the plugin fixer reads all the server assemblies before its first fix. So each
result is saved in `cache/` together with what it depends on:

- the file itself; for plugins, as it is after ModFix;
- the version of this extension and of the engines, and the DLL itself: two different builds
  with the same version numbers do not share results;
- the server assemblies: Ferrite, the framework (on Carbon also Oxide for Ferrite's assemblies),
  the other extensions and, for extensions, the Unity assemblies;
- for plugins, the symbols they are compiled with and the plugins they require (`// Requires:`).

If the file is loaded again and none of this changed, the saved result is used at once, without
even starting the engine. If something changes, the file is fixed again, always from the
original:

| What changes | What is fixed again |
|---|---|
| a plugin or extension (new version, an edit) | that file |
| another extension, added, removed or updated | all plugins and all extensions, which depend on it |
| a plugin required with `// Requires:` | the plugins that require it |
| the Unity assemblies (an update from Steam) | the extensions; then the plugins too, when the fixed extensions change (on Carbon always) |
| Ferrite or .NET (a server update), Oxide on Oxide | everything |
| Carbon (an update) | everything |
| Oxide for Ferrite's assemblies, on Carbon | everything |
| this extension or its engines (a new release) | everything |

The DLLs of the server count by name, size and date: if a host writes them again at every start
with a new date, everything is fixed again at every start, even though nothing changed.

A file is fixed again also when its copy in `fixed/` was deleted or edited, its report deleted,
or its entry in `cache/` deleted or damaged.

With extensions on the server, after the very first start plugins are fixed once more, at the
second: the extensions they compile against have all been fixed, and on Oxide they also go from
the temporary names to their own (see [Load order](#load-order)). From the third start on they
come from the cache.

The cache can be deleted at any time: each file is fixed again at its next load.

### What the log shows

A fix taken from the cache ends with `(from cache)`:

```
[FerritePort] MyPlugin.cs: 2 fixes, see data/FerritePort/fixed/plugins/MyPlugin.cs.txt (from cache)
```

The cache also remembers how the file did last time. If it had not loaded or had raised errors,
the log recalls it as soon as the file is loaded again:

```
[FerritePort] MyPlugin.cs: the last time it was loaded like this: loaded, then errors at run time: hook OnServerInitialized: NullReferenceException: Object reference not set to an instance of an object.
```

## Building

Clone the repository with its submodule, which holds the engines:

```powershell
git clone --recursive https://github.com/scalbox/Oxide.Ext.FerritePort.git
```

The same project builds two DLLs, one for Oxide and one for Carbon, from the same sources. Each
one builds against the assemblies of its own server, downloaded into `sdk` on first use:

- `sdk/oxide-ferrite-linux`: the server DLLs from Steam, Oxide for Ferrite from
  downloads.oxidemod.com;
- `sdk/carbon-ferrite-linux`: the same server DLLs, Carbon for Ferrite from its GitHub release.

On **Windows**:

```powershell
.\Build-Extension.ps1
```

On **Linux**:

```bash
./Build-Extension.sh
```

Or against Ferrite servers already on disk, without downloading the server assemblies.

On **Windows**:

```powershell
.\Build-Extension.ps1 -FerriteRoot D:\Servers\Ferrite -CarbonRoot D:\Servers\FerriteCarbon
```

On **Linux**:

```bash
./Build-Extension.sh -FerriteRoot /srv/ferrite -CarbonRoot /srv/ferrite-carbon
```

`-FerriteRoot` is a server with Oxide, `-CarbonRoot` one with Carbon. With `-Framework Oxide` or
`-Framework Carbon` only one DLL is built, and only its server is needed. The DLLs are written
to `dist/Oxide.Ext.FerritePort.dll` and `dist/Carbon.Ext.FerritePort.dll`. `-Help` lists every
parameter. On Linux the GNU-style options work too: `--help`, `--ferrite-root /srv/ferrite`,
`--carbon-root /srv/ferrite-carbon`, `--framework Carbon`.

Other parameters:

- `-Version 1.2.3` gives the DLL a version; without it, it is `0.0.0`. The cache on the server
  also depends on the DLL itself: a build with changed code fixes the files again by itself,
  even with the same version.
- `-Update` brings the server assemblies in `sdk` up to date before building: needed after an
  update of Rust, Oxide or Carbon.

On Windows the engines must be there already: clone with `--recursive`, or run
`.\Update-Engines.ps1`. On Linux the launchers download them.

### What the scripts need

| Tool | On Windows | On Linux |
|---|---|---|
| **PowerShell 7** | installed by hand: the `.ps1` scripts run in it | found on the system, when it runs on .NET 11, or in `sdk/tools/linux-x64/pwsh`; otherwise the official archive (7.7 or later) is downloaded there from GitHub and checked against the SHA-256 GitHub publishes; with no published hash, a warning says so |
| **.NET 11 SDK** | found on the system or in `sdk/tools/win-x64/dotnet-sdk`; otherwise the official archive is downloaded there from Microsoft, SHA-512 checked | the same, in `sdk/tools/linux-x64/dotnet-sdk` |
| **git** | installed by hand; when it is missing, `Update-Engines.ps1` gives the command: `winget install --id Git.Git -e` | installed with the package manager, see below |
| **DepotDownloader** | downloaded into `sdk/tools/win-x64/depotdownloader` with the server assemblies | the same, in `sdk/tools/linux-x64/depotdownloader` |

Apart from git and the Linux system packages, nothing is installed on the system: the portable
tools stay in `sdk/tools`. Each system keeps its own folder, so Windows and Linux can work on the
same project folder (WSL, a dual boot, a network share). To start again from scratch, delete
`sdk`.

### Linux system packages

`Build-Extension.sh` and `Update-Engines.sh` prepare the system, then run the `.ps1` script of
the same name with the same parameters. At every run, except for the help, they check for:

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
- Only x86_64 with glibc is supported: not ARM, and not Alpine or other musl-based systems, for
  which DepotDownloader has no build.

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
.\Update-Engines.ps1 -Version v1.2.6
```

On **Linux**:

```bash
# Show the current version and the published ones
./Update-Engines.sh -List

# Move to the latest release
./Update-Engines.sh

# Move to a given release
./Update-Engines.sh -Version v1.2.6
```

It stages the change and writes `work/commit-message.txt`. Then:

1. build with `.\Build-Extension.ps1`, or `./Build-Extension.sh` on Linux;
2. commit with `git commit -F work/commit-message.txt`.

Only releases are used, never the tip of rust-ferrite-port's main branch: every release of the
extension says which release of the engines it is built with.

## Project layout

```
Oxide.Ext.FerritePort/
  Oxide.Ext.FerritePort.csproj   the project: ModFramework=Oxide or Carbon picks the DLL
  Build-Extension.ps1            builds the two DLLs into dist
  Build-Extension.sh             the same on Linux: prepares the system, then runs the .ps1
  Update-Engines.ps1             downloads or moves the engines
  Update-Engines.sh              the same on Linux: prepares the system, then runs the .ps1
  linux/setup.sh                 what the two Linux launchers share: git, system packages, pwsh
  src/                           what the two DLLs share
    PortInfo.cs                    the DLL's version, engines and framework
    PluginFixes.cs                 the plugin fixes
    ReferenceFixes.cs              the '// Reference: Unity.X' lines of plugins
    AssemblyFixes.cs               the extension fixes
    ShimCatalog.cs                 the types rebuilt in plugins, from the engines' shims.json
    FixCache.cs, Fingerprint.cs    the fix cache and the hashes it is keyed on
    StatusBoard.cs                 what happened to every file: status.txt
    UnityAssemblies.cs             downloads and updates the Unity assemblies
    PortConfig.cs                  config/FerritePort.json
    PortLog.cs, PortFileLog.cs     the messages, in the framework's log and in logs/FerritePort
    SelfRepair.cs                  puts back what is deleted while the server runs
    ServerPaths.cs                 the server's folders and the extension's own
  src/Oxide/                     Oxide.Ext.FerritePort.dll only
    FerritePortExtension.cs        the Oxide extension: load, version, rescue
    LoadHooks.cs                   where the fixes plug into Oxide
    ExtensionRescue.cs             loads again the extensions that failed before this one
    LoadedCopies.cs                the extensions as loaded, for the compiler
    SelfInstall.cs                 moves the extension into Oxide's folder
    StrayExtensions.cs             moves into oxide/extensions the extensions written into Oxide's folder
    LogWatch.cs                    reads Oxide's log for load, hook, timer and web request errors
    StatusCommand.cs               the ferriteport.status command
  src/Carbon/                    Carbon.Ext.FerritePort.dll only
    FerritePortCarbon.cs           the Carbon package and extension: start, rescue, install, command
    CarbonHooks.cs                 where the fixes plug into Carbon
    CarbonCompatFixes.cs           completes Carbon's conversion of Oxide extensions
    CarbonLibraries.cs             registers the extensions' libraries with Carbon
    CarbonPlugins.cs               the references and symbols Carbon compiles plugins with
    CarbonLogWatch.cs              reads Carbon's log for load, hook, timer and web request errors
    OxidePackage.cs                downloads the Oxide for Ferrite assemblies the engines need
  external/rust-ferrite-port/    the engines (git submodule)
  .github/                       the release workflow, its notes and the changelog
```

Folders that git ignores: `sdk` (server assemblies and portable tools), `dist` (the DLLs), `work`
(working files), `bin` and `obj` (intermediate build files).

## Limitations

- **Plugins that require other plugins** (`// Requires:`): the required plugin is looked for in
  the plugins folder only. When it is not there, its types show up as errors left in the report,
  which says so. The fixes that do not depend on those types are applied all the same.
- **Extensions loaded before this one**, only at its first start and, on Oxide, at the first
  start after an update of it: those that loaded run without its fixes until the next start. On
  Oxide, in those rescued under a temporary name, code that looks for the extension by its own
  assembly name may not find it, which is rare. See [The first start](#the-first-start).
- **Extensions updated while the server runs**, on Oxide: the new version is moved into
  `oxide/extensions`, but until the restart the one already loaded stays in use. A warning in the
  console says so. If the update comes while the server stops, after the last check, the file is
  moved at the next start.
- **Approximate fixes**: some features have no exact counterpart: `Rigidbody.maxLinearVelocity`
  (the speed can exceed the limit for one physics step), `NavMeshObstacle` (it does not change
  the navmesh) and, on Carbon, `GetFunction` of the libraries. The report marks them, and they
  deserve a test in game.
- **Unity types rebuilt in extensions**: only the multipart forms. The other Unity classes with no
  twin on Ferrite become empty, and an extension that uses `WWWForm.AddBinaryData` is not fixed.
- **Features gone from the game**: if the game no longer has a feature, such as workbench
  experimenting, there is nothing to fix: the plugin needs an update.
- **Harmony patches on the game's async methods**: on Ferrite some game methods return
  `ValueTask`, such as `CompanionServer.Handlers.MapMarkers.Execute`, and Harmony cannot patch
  those methods (`Method not found: '?'`), before it even reaches the plugin's code. This extension
  cannot fix it: it takes an update of the plugin or of Harmony in Oxide and Carbon. The plugin
  loads without that patch.
- **Performance**: the first plugin fixed after a start takes a few seconds more, while the
  fixer reads the server assemblies; the next ones reuse them, until the references or the
  symbols of the compilation change: a plugin with different `// Reference:` lines, or a new
  compile batch, has them read again. On Carbon the check as Carbon adds another read. Plugins
  taken from the [cache](#the-fix-cache) skip this.
- **Errors after loading**: they are told apart by what Oxide, or Carbon, writes in its log. An
  error in an extension's code is attributed to it only when the message names the extension,
  and only for the extensions this extension changed.
- **Downloads from the server**: the Unity assemblies need the server to reach Steam, GitHub and
  downloads.oxidemod.com. Where the host blocks them, provide the assemblies yourself, see
  [Unity assemblies for extensions](#unity-assemblies-for-extensions). Oxide for Unity is
  downloaded unverified: oxidemod.com publishes no hash for its packages. On Carbon the server
  must also reach downloads.oxidemod.com for
  [Oxide for Ferrite's assemblies](#oxide-for-ferrites-assemblies-on-carbon), downloaded
  unverified for the same reason.

## Releases

Every version gets its own git tag, `vMAJOR.MINOR.PATCH`. Each tag pushed to GitHub starts the
`Release` workflow, which:

- builds `Oxide.Ext.FerritePort.dll` and `Carbon.Ext.FerritePort.dll`, with the version of the
  tag;
- attaches them to a GitHub release titled
  `Oxide.Ext.FerritePort and Carbon.Ext.FerritePort <tag>`, next to the source archives GitHub
  adds;
- writes the release description: first what is new in that version, from
  `.github/changelog/<tag>.md` (also the message of the annotated tag), then the version of
  rust-ferrite-port the engines come from, then `.github/release-notes.md`, the part that is the
  same for every version.

A tag deleted and pushed again rebuilds its release from scratch.

## Support and contributing

### A plugin or an extension does not work or does not compile

1. Open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) on this repository.
2. Attach `status.txt`, the day's log, the report of the file and, if needed, the console log or
   `Carbon.Harmony.log`: when and where to find them is explained in
   [Plugins or extensions that do not work](#plugins-or-extensions-that-do-not-work).
3. Instead of the plugin or extension, give its name, its version and the link to the page you
   downloaded it from.

**Never upload the plugin or extension in an issue, nor its fixed copies**, above all if it is a
paid one: an issue is public, and the file belongs to its author.

If the original is needed for the tests, we ask you for it privately:

- if you opened an issue, we contact you there to have it sent privately;
- if you wrote to us on Discord, with a private message on Discord.

> **The file is used for the tests only, and then deleted.**

### Questions and private contact

For questions, open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues) on this
repository, or message me privately on Discord, **Scalbox**: <https://scalbox.com/discord>.

### Contributing

> **Volunteers wanted for testing and development.**

How you can help:

- **Testing:** try plugins and extensions on your Ferrite server, with Oxide or Carbon, and report
  what does not work (see
  [A plugin or an extension does not work or does not compile](#a-plugin-or-an-extension-does-not-work-or-does-not-compile));
- **Development:** fixes and new features, in C#.

To offer your help, open an issue or message me on Discord, **Scalbox**:
<https://scalbox.com/discord>.

## Third-party code

The plugins and extensions this extension fixes are someone else's product. The copies saved in
`data/FerritePort`, on Oxide as on Carbon, are modified copies:

- use them on your own server only;
- do not redistribute them.

## License

[MIT](LICENSE).

## Credits

Developed with the help of [Claude Code](https://claude.com/claude-code).
