> **Related projects, 100% compatible with Oxide and Carbon for Ferrite:**
>
> - **[Rust All-in-One Pterodactyl Egg](https://github.com/scalbox/rust-all-in-one-ferrite-pterodactyl-egg)**:
>   a Pterodactyl egg for classic and Ferrite Rust servers, with Vanilla, Oxide and Carbon, that
>   installs, updates and repairs the server and the framework by itself.
> - **[rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port)**: the scripts for Windows
>   and Linux that port plugins and extensions to Ferrite on your PC, with the same engines as this
>   extension.

Two DLLs, `Oxide.Ext.FerritePort.dll` for Oxide and `Carbon.Ext.FerritePort.dll` for Carbon, that
port plugins (`.cs`) and extensions (`Oxide.Ext.*.dll`, and on Carbon also the other DLLs in
`carbon/extensions`) written for Unity-based Rust to Ferrite, while the server loads them. 100%
compatible with both frameworks, with the same fixes and the same engines as
[rust-ferrite-port](https://github.com/scalbox/rust-ferrite-port).

Oxide and Carbon hand every file to Ferrite's official fixer (ModFix). It works in the same way on
both, with the same fixes, and on both it makes only the simple ones. FerritePort steps in only
where ModFix falls short, in memory, and never changes the original files.

## What it does

- **Plugins**, at every compilation: `// Reference: Unity.*` lines point to the right Ferrite
  assembly, then the errors the fixer recognises are fixed on their line (`UnityEngine.*` names,
  APIs with another signature, Harmony patches, reflection), and the Unity types Ferrite lacks
  are rebuilt at the end of the file. On Carbon the plugin is also checked as Carbon compiles it,
  and what only Carbon refuses is fixed too.
- **Extensions**, at every start, before ModFix: Unity types point to their Ferrite twins, Unity's
  multipart forms (Discord webhooks) are rebuilt, the other calls with no equivalent become empty,
  every reference is checked. What Carbon would refuse or drop is fixed too, the libraries an
  extension registers included, and on Carbon FerritePort also completes Carbon's conversion.

## The two DLLs

They come from the same sources. There are two because each framework reads every type of the
DLL it loads: a DLL that cited both Oxide and Carbon would load on neither. They cannot be
swapped: use the one of your framework. The source archives GitHub adds do not include the
engines: to build, clone with `git clone --recursive`.

## Getting started

1. Copy `Oxide.Ext.FerritePort.dll` into `oxide/extensions`, or `Carbon.Ext.FerritePort.dll` into
   `carbon/extensions`.
2. Start or restart the server: it works from that start, with no second restart.

At its first start the DLL moves itself where the framework loads it first: on Oxide into Oxide's
own folder (`oxide/.oxide` on many hosts), on Carbon into `carbon/managed/packages`, before every
extension and plugin. To update it, put the new version in the extensions folder again and
restart the server. On Carbon start it twice: the first start installs the new version, the second
one runs it.

| | Oxide | Carbon |
|---|---|---|
| Options | `oxide/config/FerritePort.json` | `carbon/configs/FerritePort.json` |
| Log of the day | `oxide/logs/FerritePort` | `carbon/logs/FerritePort` |
| Status, fixed copies with their report, cache | `oxide/data/FerritePort` | `carbon/data/FerritePort` |

The status (`status.txt`, or the `ferriteport.status` command) says what happened to every file.
The Unity assemblies for extensions are downloaded from Steam by the extension itself; on Carbon it
also downloads Oxide for Ferrite's assemblies from downloads.oxidemod.com, used as references only.
What is deleted by hand while the server runs is put back by itself. On Oxide, an extension that
updates itself into Oxide's own folder is moved into `oxide/extensions`, so that only one copy of
it loads.

**Requirements:** a Ferrite server with Oxide for Ferrite or Carbon for Ferrite, and the
FerritePort DLL for that framework.

**Status:** 100% compatible with Oxide for Ferrite and with Carbon for Ferrite, in the same way.

## Support and contributing

**A plugin or an extension does not work or does not compile:**

1. Open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues).
2. Attach `status.txt`, the day's log, the file's report and, if needed, the console log or
   `carbon/logs/Carbon.Harmony.log` (see the README).
3. Instead of the plugin or extension, give its name, its version and its download link.

**Never upload the plugin or extension in an issue, nor its fixed copies**, above all if it is a
paid one: an issue is public. If the original is needed, we ask you for it privately, from the
issue or on Discord, wherever you wrote to us.

> **The file is used for the tests only, and then deleted.**

---

> **Questions?** Open an [issue](https://github.com/scalbox/Oxide.Ext.FerritePort/issues), or
> message **Scalbox** privately on Discord: <https://scalbox.com/discord>.

> **Volunteers wanted** for testing and development: if you run a Ferrite server with Oxide or
> Carbon, or you code in C#, get in touch through an issue or on Discord.
