An Oxide extension that ports plugins (`.cs`) and extensions (`Oxide.Ext.*.dll`) written for
Unity-based Rust to Ferrite, the .NET 11 engine of the Rust dedicated server, while the server
loads them.

Oxide for Ferrite hands every plugin and extension to Ferrite's official fixer (ModFix), which
only fixes the simple cases: to plugins it adds `using Ferrite;` and little more, and it refuses
the extensions it cannot fix. The rest does not compile or does not load: `UnityEngine.*` names
written in full, APIs with another signature on Ferrite, files ModFix gives up on,
`// Reference: Unity.*` lines.

This is a support extension: it lets Ferrite and Oxide do their work and steps in only where they
fall short, with the fixes of [rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port)
and the same engines.

## How it works

- **Plugins**, every time Oxide compiles them. The `// Reference: Unity.*` lines are pointed to
  the right Ferrite assembly. Then, after ModFix, the plugin is compiled against the server, and
  the errors the fixer recognises are fixed on their line: `UnityEngine.*` names, APIs with
  another signature, Harmony patches, reflection. The Unity types Ferrite lacks are rebuilt at
  the end of the file. The lines keep their numbers.
- **Extensions**, at every start, before ModFix. The DLL is rewritten in memory: Unity types point
  to their Ferrite twins, calls with no equivalent become empty, every reference is checked.
  ModFix so gets a DLL it can accept, and plugins compile against the extension as it was loaded.

## What is in the release

- `Oxide.Ext.FerritePort.dll`: the extension.
- `Source code (zip)` and `Source code (tar.gz)`: added by GitHub. They do not include the
  engines, which come from the rust-ferrite-port submodule: to build from source, clone the
  repository with `git clone --recursive` (see the README).

## Getting started

1. Copy `Oxide.Ext.FerritePort.dll` into the `oxide/extensions` folder of the Ferrite server.
2. Start the server, or restart it. The log shows `[FerritePort] Version ...` when the extension
   loads. It works from that start: no second restart is needed.

At its first start the extension moves itself into Oxide's own folder (`oxide/.oxide` on many
hosts), so that from the next start it loads before every other extension. To update it, put
the new version in `oxide/extensions` the same way.

To remove it, with the server stopped, delete `Oxide.Ext.FerritePort.dll` from Oxide's folder and
from `oxide/extensions`, and if you like `oxide/config/FerritePort.json`, `oxide/logs/FerritePort`
and `oxide/data/FerritePort` (see the README).

The Unity assemblies that extensions using Unity types need are downloaded from Steam by the
extension itself, into `oxide/data/FerritePort/unity`, and kept up to date. They can also be
copied there by hand, with `DownloadUnityAssemblies` set to `false` in
`oxide/config/FerritePort.json` (see the README). Plugins need nothing more.

Like a plugin, the extension writes in Oxide's folders:

- `oxide/config/FerritePort.json`: the download of the Unity assemblies, the days of logs to
  keep, the plugins and extensions to leave alone;
- `oxide/logs/FerritePort`: the log of each day;
- `oxide/data/FerritePort`: `status.txt`, with what happened to every file (fixed, loaded,
  errors afterwards), also shown by the `ferriteport.status` command; the fixed copies in
  `fixed/`, each with a `.txt` report of what was changed; the extensions as loaded in
  `loaded/`; the cache.

The originals in `oxide/plugins` and `oxide/extensions` are never changed: the fixes are made in
memory while Oxide loads the files, and the result is cached. A file is fixed again, from the
original, only when it or something it depends on changes.

What is deleted by hand while the server runs is put back by itself.

**Requirements:** a Ferrite server with Oxide for Ferrite installed.

**Status:** in development. On Oxide for Ferrite, the first version is being tested on servers.
Carbon support comes next.

## Support and contributing

- **Problems or questions:** open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues).
- **Private contact:** message **Scalbox** on Discord: <https://scalbox.com/discord>.
- **Contributing:** volunteers for testing and development are welcome, get in touch.
