using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using RustFerritePort;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Oxide for Ferrite's assemblies, in data/FerritePort/oxide on a Carbon server. The engines
    /// fix plugins and extensions as Oxide sees them, as the converters do, and then Carbon
    /// translates the result: a plugin's source and an extension still name Oxide's types. So
    /// the engines read Oxide's assemblies as references, from the package oxidemod.com
    /// publishes, as the converters read the SDK. They are never loaded into the server, except
    /// Oxide.Publicize, the publicizer the engines run, and Oxide.References, which it needs:
    /// these two go into a load context of their own (<see cref="PublicizerContext"/>), where
    /// nothing but the engines sees them. Carbon removes Oxide.References from the server on
    /// purpose, and extensions built for Oxide still name it in their attributes: loaded where
    /// everyone sees it, it would change what those names resolve to. Oxide.Core is never
    /// loaded: Carbon stops a server where it finds it.
    ///
    /// Nothing here may stop a load: without the package, extensions and plugins go on to
    /// Carbon as they are.
    /// </summary>
    internal static class OxidePackage
    {
        /// <summary>Where oxidemod.com publishes the packages of Oxide for Ferrite.</summary>
        private const string OxideForFerrite = "https://downloads.oxidemod.com/artifacts/Oxide.Rust/ferrite/";

        /// <summary>The assemblies the engines need from the package: without one, it is downloaded again.</summary>
        private static readonly string[] Needed =
        {
            "Oxide.Core.dll", "Oxide.CSharp.dll", "Oxide.Rust.dll", "Oxide.Common.dll", "Oxide.References.dll",
            "Oxide.Publicize.dll", "JetBrains.Annotations.dll"
        };

        /// <summary>The only assemblies of the package loaded, in their own context, by name.</summary>
        private static readonly string[] Loadable = { "Oxide.Publicize", "Oxide.References" };

        /// <summary>1 while a download runs, 0 otherwise.</summary>
        private static int _running;

        /// <summary>
        /// Whether a download failed since the start: the repair then waits for the next start,
        /// instead of trying again every 30 s.
        /// </summary>
        private static bool _failed;

        /// <summary>The last thing known about the package, for the status.</summary>
        private static string _state = "not checked yet";

        /// <summary>
        /// data/FerritePort/oxide/bin: the DLLs Oxide's package puts in Ferrite's bin over Steam's,
        /// such as Assembly-CSharp with Oxide's hooks. The compilation as Oxide takes these
        /// instead of bin's, as on an Oxide server.
        /// </summary>
        public static string BinDir
        {
            get { return Path.Combine(ServerPaths.OxideDir, "bin"); }
        }

        /// <summary>Whether an entry of the package sits directly in its bin folder.</summary>
        /// <param name="entry">The entry of the zip.</param>
        /// <returns>True for bin/name.dll.</returns>
        private static bool InBin(ZipArchiveEntry entry)
        {
            var path = entry.FullName.Replace('\\', '/');
            return path.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) && path.Substring(4) == entry.Name;
        }

        /// <summary>The folder of an entry of the package, with forward slashes.</summary>
        /// <param name="entry">The entry of the zip.</param>
        /// <returns>Its path without the file name; empty at the top.</returns>
        private static string Folder(ZipArchiveEntry entry)
        {
            var path = entry.FullName.Replace('\\', '/');
            return path.Substring(0, path.Length - entry.Name.Length);
        }

        /// <summary>Whether every assembly the engines need is in data/FerritePort/oxide.</summary>
        public static bool Present
        {
            get { return Needed.All(name => File.Exists(Path.Combine(ServerPaths.OxideDir, name))); }
        }

        /// <summary>One line for the status.</summary>
        /// <returns>"present" or "missing", then the state of the download.</returns>
        public static string Describe()
        {
            return (Present ? "present" : "missing") + ", " + _state;
        }

        /// <summary>
        /// At start, before anything is fixed: downloads the package when it is missing (the
        /// start waits, the first time only), then loads the publicizer for the engines.
        /// </summary>
        public static void Prepare()
        {
            if (Present)
            {
                _state = "update check after the server starts";
            }
            else
            {
                PortLog.Info("Downloading Oxide for Ferrite's assemblies into data/FerritePort/oxide: the engines read them,"
                    + " as the converters do. The start waits for it, this happens only once");
                Download("once the server has started");
            }

            LoadPublicizer();
        }

        /// <summary>
        /// Loads Oxide.Publicize into <see cref="PublicizerContext"/> and hands it to the engines.
        /// Without it the plugins go on to Carbon as they are.
        /// </summary>
        private static void LoadPublicizer()
        {
            try
            {
                if (OxidePublicizer.Assembly != null || !Present)
                {
                    return;
                }

                var context = new PublicizerContext();
                OxidePublicizer.Assembly = context.LoadFromAssemblyName(new AssemblyName("Oxide.Publicize"));
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not load Oxide's publicizer from data/FerritePort/oxide: plugins are not fixed", exception);
            }
        }

        /// <summary>
        /// Once the server has started: downloads the package again, in the background, and loads
        /// the publicizer if the download at the start had failed.
        /// </summary>
        public static void CheckForUpdates()
        {
            Task.Run(() =>
            {
                Download();
                LoadPublicizer();
            });
        }

        /// <summary>
        /// While the server runs: the package deleted by hand, or part of it, is downloaded again
        /// in the background, and the publicizer loaded if the start could not. Not after a
        /// failed download, which waits for the next start. Never throws.
        /// </summary>
        public static void Repair()
        {
            try
            {
                if (_failed || Volatile.Read(ref _running) == 1 || (Present && Directory.Exists(BinDir)))
                {
                    return;
                }

                PortLog.Warning("Oxide for Ferrite's assemblies in data/FerritePort/oxide were deleted: downloading them again"
                    + " in the background. Until then plugins compiled again go on to Carbon as they are");
                Task.Run(() =>
                {
                    Download();
                    LoadPublicizer();
                });
            }
            catch (Exception exception)
            {
                PortLog.Error("Could not download again Oxide for Ferrite's assemblies", exception);
            }
        }

        /// <summary>
        /// Downloads the package and extracts its Oxide assemblies into data/FerritePort/oxide,
        /// each written beside its old copy and then moved over it. One at a time; never throws.
        /// </summary>
        /// <param name="retry">When a failed download is tried again, for the log.</param>
        private static void Download(string retry = "at the next start")
        {
            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                return;
            }

            try
            {
                var windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
                var url = OxideForFerrite + (windows ? "Oxide.Rust.zip" : "Oxide.Rust-linux.zip");
                byte[] data;
                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("Carbon.Ext.FerritePort");
                    // oxidemod.com publishes no hash for its packages: the download is not verified.
                    data = client.GetByteArrayAsync(url).GetAwaiter().GetResult();
                }

                Directory.CreateDirectory(BinDir);
                var changed = 0;
                using (var zip = new ZipArchive(new MemoryStream(data)))
                {
                    // Every DLL of Oxide's folder (the one of Oxide.Core.dll: its own assemblies,
                    // JetBrains.Annotations, ...), which Oxide gives to every plugin, and the DLLs
                    // the package puts in bin over Steam's (Assembly-CSharp with Oxide's hooks, ...).
                    var dlls = zip.Entries.Where(e => e.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToArray();
                    var core = dlls.FirstOrDefault(e => !InBin(e) && string.Equals(e.Name, "Oxide.Core.dll", StringComparison.OrdinalIgnoreCase));
                    var folder = core != null ? Folder(core) : null;
                    var oxide = dlls
                        .Where(e => !InBin(e) && (string.Equals(Folder(e), folder, StringComparison.OrdinalIgnoreCase)
                            || e.Name.StartsWith("Oxide.", StringComparison.OrdinalIgnoreCase)))
                        .GroupBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                        .Select(g => g.First())
                        .ToArray();
                    var missing = Needed.Where(n => !oxide.Any(e => string.Equals(e.Name, n, StringComparison.OrdinalIgnoreCase)));
                    if (missing.Any())
                    {
                        throw new InvalidOperationException("the Oxide for Ferrite package has no " + string.Join(", ", missing));
                    }

                    var entries = oxide.Select(e => Tuple.Create(e, Path.Combine(ServerPaths.OxideDir, e.Name)))
                        .Concat(dlls.Where(InBin).Select(e => Tuple.Create(e, Path.Combine(BinDir, e.Name))));
                    foreach (var pair in entries)
                    {
                        var entry = pair.Item1;
                        var target = pair.Item2;
                        byte[] bytes;
                        using (var stream = entry.Open())
                        using (var copy = new MemoryStream())
                        {
                            stream.CopyTo(copy);
                            bytes = copy.ToArray();
                        }

                        if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes))
                        {
                            continue;
                        }

                        var temp = target + ".new";
                        File.WriteAllBytes(temp, bytes);
                        File.Move(temp, target, true);
                        changed++;
                    }
                }

                _failed = false;
                _state = (changed > 0 ? "updated " : "up to date, checked ") + StatusBoard.Time(DateTime.Now);
                if (changed > 0)
                {
                    PortLog.Info("Oxide for Ferrite's assemblies updated in data/FerritePort/oxide (" + changed + " files)");
                }
            }
            catch (Exception exception)
            {
                _failed = true;
                _state = "download failed " + StatusBoard.Time(DateTime.Now) + ": " + exception.Message;
                PortLog.Warning("Could not download Oxide for Ferrite's assemblies (" + exception.Message + ")."
                    + (Present
                        ? " The copy in data/FerritePort/oxide is used."
                        : " Until they are there, extensions and plugins go on to Carbon as they are; the download is"
                          + " tried again " + retry));
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        }

        /// <summary>
        /// The load context of Oxide.Publicize and Oxide.References: loaded from their bytes in
        /// data/FerritePort/oxide, so that the files stay free to be updated. Every other
        /// assembly they need (.NET's) comes from the default context.
        /// </summary>
        private sealed class PublicizerContext : AssemblyLoadContext
        {
            /// <summary>A context that is never unloaded: the publicizer serves until the server stops.</summary>
            public PublicizerContext() : base("FerritePort.OxidePublicizer", false)
            {
            }

            /// <summary>Loads the two assemblies of the publicizer; any other name is left to the default context.</summary>
            /// <param name="name">The assembly asked for.</param>
            /// <returns>The assembly, or null for the default context to load it.</returns>
            protected override Assembly Load(AssemblyName name)
            {
                if (!Loadable.Contains(name.Name, StringComparer.OrdinalIgnoreCase))
                {
                    return null;
                }

                var file = Path.Combine(ServerPaths.OxideDir, name.Name + ".dll");
                if (!File.Exists(file))
                {
                    return null;
                }

                using (var stream = new MemoryStream(File.ReadAllBytes(file)))
                {
                    return LoadFromStream(stream);
                }
            }
        }
    }
}
