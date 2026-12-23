using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Mono.Cecil;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// The Unity assemblies the extension fixes need, in oxide/data/FerritePort/unity, as the
    /// converters of rust-ferrite-port get them: the RustDedicated_Data/Managed DLLs of the
    /// Unity build of Rust (the public branch on Steam), through DepotDownloader, plus Oxide for
    /// Unity on top. DepotDownloader keeps Steam's manifests next to them, so an update fetches
    /// only the files that changed.
    ///
    /// Nothing here may stop a load: a failed download is logged, and the extensions that need
    /// the assemblies are passed on to Ferrite's fixer as they are, as without the download.
    /// </summary>
    internal static class UnityAssemblies
    {
        /// <summary>The Steam app of the Rust dedicated server.</summary>
        private const int RustAppId = 258550;

        /// <summary>GitHub's API for the latest release of DepotDownloader.</summary>
        private const string DepotDownloaderRelease = "https://api.github.com/repos/SteamRE/DepotDownloader/releases/latest";

        /// <summary>Where oxidemod.com publishes the release packages of Oxide for Unity.</summary>
        private const string OxideForUnity = "https://downloads.oxidemod.com/artifacts/Oxide.Rust/release/";

        /// <summary>The folder of the Managed DLLs, in the depot and in Oxide's package.</summary>
        private const string ManagedPrefix = "RustDedicated_Data/Managed/";

        /// <summary>
        /// The longest wait for DepotDownloader when the start waits for it: a first download
        /// must not hold the server forever.
        /// </summary>
        private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(15);

        /// <summary>The longest wait for DepotDownloader in a background download.</summary>
        private static readonly TimeSpan BackgroundTimeout = TimeSpan.FromMinutes(60);

        /// <summary>The state shown when DownloadUnityAssemblies is off in the config.</summary>
        private static readonly string DownloadOff = "automatic download off in " + ServerPaths.ConfigHint;

        /// <summary>1 while a download runs, 0 otherwise: one at a time (<see cref="Guarded"/>).</summary>
        private static int _running;

        /// <summary>Whether this start already brought the assemblies up to date with Steam.</summary>
        private static bool _synced;

        /// <summary>Whether a download failed: no other is tried until the next start.</summary>
        private static bool _failed;

        /// <summary>The last thing known about the download, for <see cref="Describe"/>.</summary>
        private static string _state = "not checked yet";

        /// <summary>Whether the server runs on Windows: picks the packages to download.</summary>
        private static bool IsWindows
        {
            get { return RuntimeInformation.IsOSPlatform(OSPlatform.Windows); }
        }

        /// <summary>Whether the assemblies are there, downloaded or copied by hand.</summary>
        public static bool Present
        {
            get { return File.Exists(Path.Combine(ServerPaths.UnityManaged, "UnityEngine.CoreModule.dll")); }
        }

        /// <summary>One line for the status.</summary>
        /// <returns>"present" or "missing", then the state of the download.</returns>
        public static string Describe()
        {
            return (Present ? "present" : "missing") + ", " + _state;
        }

        /// <summary>
        /// At load, before the other extensions. Missing and needed: downloaded now, the start
        /// waits. Missing and not needed yet: downloaded in the background.
        /// </summary>
        public static void Prepare()
        {
            if (Present)
            {
                // The check runs once the extensions are loaded on Oxide, once the server starts
                // on Carbon (FerritePortCarbon.OnServerInitialized).
#if CARBON
                const string Pending = "update check after the server starts";
#else
                const string Pending = "update check after the extensions are loaded";
#endif
                _state = PortConfig.Current.DownloadUnityAssemblies ? Pending : DownloadOff;
                return;
            }

            var needing = ExtensionsUsingUnity();
            if (!PortConfig.Current.DownloadUnityAssemblies)
            {
                _state = DownloadOff;
                if (needing.Length > 0)
                {
                    PortLog.Warning("No Unity assemblies in data/FerritePort/unity, and their download is off in "
                        + ServerPaths.ConfigHint + ": " + string.Join(", ", needing) + " cannot be fixed");
                }

                return;
            }

            if (needing.Length > 0)
            {
                PortLog.Info("Downloading the Unity assemblies from Steam, needed by " + string.Join(", ", needing)
                    + ": the start waits for it, this happens only once");
                Run(StartTimeout);
            }
            else
            {
                PortLog.Info("Downloading the Unity assemblies from Steam in the background, for extensions that will need them");
                Task.Run(() => Run(BackgroundTimeout));
            }
        }

        /// <summary>
        /// Once the extensions are loaded: fetches what changed on Steam, in the background.
        /// </summary>
        public static void CheckForUpdates()
        {
            // Already fresh when this start downloaded them.
            if (!Present || !PortConfig.Current.DownloadUnityAssemblies || _synced)
            {
                return;
            }

            Task.Run(() => Run(BackgroundTimeout));
        }

        /// <summary>
        /// While the server runs: the assemblies or DepotDownloader deleted by hand are downloaded
        /// again in the background, and so are the assemblies missing when their download is turned
        /// on. Not after a failed download, which waits for the next start.
        /// </summary>
        public static void Repair()
        {
            if (!PortConfig.Current.DownloadUnityAssemblies || _failed || Volatile.Read(ref _running) == 1)
            {
                return;
            }

            if (!Present)
            {
                // Deleted by hand, or their download has just been turned on in the configuration.
                PortLog.Warning("The Unity assemblies are not in data/FerritePort/unity: downloading them in the background");
                Task.Run(() => Run(BackgroundTimeout));
            }
            else if (!File.Exists(DepotDownloaderExe))
            {
                // Deleted by hand, or never downloaded: the assemblies were copied by hand.
                PortLog.Warning("DepotDownloader is not in data/FerritePort/tools: downloading it in the background");
                Task.Run(() => Guarded(() => ResolveDepotDownloader()));
            }
        }

        /// <summary>Runs one download at a time; a failure is logged and waits for the next start.</summary>
        /// <param name="action">The download; skipped when another one is running.</param>
        private static void Guarded(Action action)
        {
            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                return;
            }

            try
            {
                action();
            }
            catch (Exception exception)
            {
                _failed = true;
                _state = "download failed " + StatusBoard.Time(DateTime.Now) + ": " + exception.Message;
                PortLog.Warning("Could not download the Unity assemblies (" + exception.Message + "). "
                    + (Present
                        ? "Those in data/FerritePort/unity are used; the download is tried again at the next start"
                        : "Extensions that use Unity types are passed on to Ferrite's fixer as they are; the download is"
                          + " tried again at the next start, or copy them by hand into data/FerritePort/unity"));
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        }

        /// <summary>The user extensions that reference Unity assemblies, by file name.</summary>
        /// <returns>
        /// The user's extensions, not left alone, that reference UnityEngine* or Unity.*;
        /// empty when the folder cannot be read.
        /// </returns>
        private static string[] ExtensionsUsingUnity()
        {
            var found = new List<string>();
            try
            {
                foreach (var file in Directory.GetFiles(ServerPaths.UserExtensions, ServerPaths.ExtensionPattern))
                {
                    if (AssemblyFixes.IsLeftAlone(file))
                    {
                        continue;
                    }

                    try
                    {
                        using (var module = ModuleDefinition.ReadModule(file, new ReaderParameters { InMemory = true }))
                        {
                            if (module.AssemblyReferences.Any(r => r.Name.StartsWith("UnityEngine", StringComparison.Ordinal)
                                || r.Name.StartsWith("Unity.", StringComparison.Ordinal)))
                            {
                                found.Add(Path.GetFileName(file));
                            }
                        }
                    }
                    catch (Exception exception) when (exception is BadImageFormatException || exception is IOException)
                    {
                        // Not a .NET assembly, or locked: Oxide will say what it is.
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // No list: nothing is downloaded at start, the background download still runs.
            }

            return found.ToArray();
        }

        /// <summary>Downloads or updates the assemblies; one run at a time. Never throws.</summary>
        /// <param name="timeout">The longest wait for DepotDownloader.</param>
        private static void Run(TimeSpan timeout)
        {
            Guarded(() => Sync(timeout));
        }

        /// <summary>
        /// Brings unity/ up to date: the Managed DLLs from Steam, then Oxide for Unity on top when
        /// Steam changed something, the last update stopped halfway or Oxide's DLLs are missing.
        /// Throws on any failure.
        /// </summary>
        /// <param name="timeout">The longest wait for DepotDownloader.</param>
        private static void Sync(TimeSpan timeout)
        {
            _state = "downloading";
            if (!Present)
            {
                // Steam's manifests, left behind when the DLLs were deleted, would make
                // DepotDownloader believe they are still there: a full download instead.
                var manifests = Path.Combine(ServerPaths.UnityDir, ".DepotDownloader");
                if (Directory.Exists(manifests))
                {
                    Directory.Delete(manifests, true);
                }
            }

            var before = Fingerprint.OfFolder(ServerPaths.UnityManaged, "*.dll");
            var started = DateTime.UtcNow;

            var depotDownloader = ResolveDepotDownloader();

            // There from before Steam's files are touched until Oxide's are on top: an update that
            // stops halfway (Steam's done, Oxide's failed) is completed at the next run, which
            // would find nothing new on Steam. Outside the download folder, as the file list is.
            var pending = Path.Combine(ServerPaths.ToolsDir, "oxide-for-unity.pending.txt");
            var interrupted = File.Exists(pending);
            Directory.CreateDirectory(ServerPaths.ToolsDir);
            File.WriteAllText(pending, "Internal to FerritePort: Oxide for Unity still has to be put on top of Steam's files.");

            SyncFromSteam(depotDownloader, timeout);
            var managed = Path.Combine(ServerPaths.UnityDir, "RustDedicated_Data", "Managed");
            if (!File.Exists(Path.Combine(managed, "UnityEngine.CoreModule.dll")))
            {
                throw new InvalidOperationException("the Steam download left no RustDedicated_Data/Managed/UnityEngine.CoreModule.dll");
            }

            // Oxide for Unity goes on top after every change: its own DLLs, and the
            // Assembly-CSharp it patches. Its types (the Newtonsoft converters, for example)
            // are cited by many extensions.
            var steamChanged = Fingerprint.OfFolder(managed, "*.dll") != before;
            if (steamChanged || interrupted || !File.Exists(Path.Combine(managed, "Oxide.References.dll")))
            {
                InstallOxideForUnity(managed);
            }

            File.Delete(pending);
            _synced = true;
            var seconds = (int)(DateTime.UtcNow - started).TotalSeconds;
            if (Fingerprint.OfFolder(ServerPaths.UnityManaged, "*.dll") != before)
            {
                _state = "updated " + StatusBoard.Time(DateTime.Now);
                PortLog.Info("Unity assemblies downloaded into data/FerritePort/unity in " + seconds
                    + " s: extensions are fixed again with them at their next load");
            }
            else
            {
                _state = "up to date, checked " + StatusBoard.Time(DateTime.Now);
            }
        }

        /// <summary>The DepotDownloader executable, in tools/depotdownloader.</summary>
        private static string DepotDownloaderExe
        {
            get
            {
                return Path.Combine(ServerPaths.ToolsDir, "depotdownloader", IsWindows ? "DepotDownloader.exe" : "DepotDownloader");
            }
        }

        /// <summary>
        /// An HTTP client for GitHub and oxidemod.com, with a User-Agent and a 5-minute timeout.
        /// </summary>
        /// <returns>A new client; the caller disposes it.</returns>
        private static HttpClient NewClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            // GitHub's API refuses requests without a User-Agent.
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Oxide.Ext.FerritePort");
            return client;
        }

        /// <summary>
        /// DepotDownloader in tools/depotdownloader, from its latest GitHub release when missing,
        /// checked against the SHA-256 GitHub publishes for it when there is one.
        /// </summary>
        /// <returns>The path of the executable.</returns>
        private static string ResolveDepotDownloader()
        {
            var exe = DepotDownloaderExe;
            var folder = Path.GetDirectoryName(exe);
            if (File.Exists(exe))
            {
                return exe;
            }

            var assetName = IsWindows ? "DepotDownloader-windows-x64.zip" : "DepotDownloader-linux-x64.zip";
            using (var client = NewClient())
            {
                string url;
                string expectedHash = null;
                string tag;
                using (var release = JsonDocument.Parse(client.GetStringAsync(DepotDownloaderRelease).GetAwaiter().GetResult()))
                {
                    tag = release.RootElement.GetProperty("tag_name").GetString();
                    var asset = release.RootElement.GetProperty("assets").EnumerateArray()
                        .FirstOrDefault(a => a.GetProperty("name").GetString() == assetName);
                    if (asset.ValueKind != JsonValueKind.Object)
                    {
                        throw new InvalidOperationException("no " + assetName + " in the DepotDownloader release " + tag);
                    }

                    url = asset.GetProperty("browser_download_url").GetString();
                    JsonElement digest;
                    if (asset.TryGetProperty("digest", out digest) && digest.ValueKind == JsonValueKind.String
                        && digest.GetString().StartsWith("sha256:", StringComparison.Ordinal))
                    {
                        expectedHash = digest.GetString().Substring(7);
                    }
                }

                var data = client.GetByteArrayAsync(url).GetAwaiter().GetResult();
                if (expectedHash != null)
                {
                    var actual = Convert.ToHexString(SHA256.HashData(data));
                    if (!string.Equals(actual, expectedHash, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("the DepotDownloader download does not match the hash GitHub publishes");
                    }
                }
                else
                {
                    PortLog.Warning("DepotDownloader " + tag + ": GitHub publishes no hash for it, download not verified");
                }

                Directory.CreateDirectory(folder);
                using (var zip = new ZipArchive(new MemoryStream(data)))
                {
                    zip.ExtractToDirectory(folder, true);
                }

                if (!File.Exists(exe))
                {
                    throw new InvalidOperationException("the DepotDownloader package has no " + Path.GetFileName(exe));
                }

                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(exe, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
                }

                PortLog.Info("DepotDownloader " + tag + " downloaded into data/FerritePort/tools");
                return exe;
            }
        }

        /// <summary>The RustDedicated_Data/Managed DLLs of the public branch, into unity/.</summary>
        /// <param name="depotDownloader">The path of the DepotDownloader executable.</param>
        /// <param name="timeout">The longest wait for DepotDownloader; then it is killed.</param>
        private static void SyncFromSteam(string depotDownloader, TimeSpan timeout)
        {
            Directory.CreateDirectory(ServerPaths.UnityDir);

            // The file list sits outside the download folder: DepotDownloader would otherwise
            // see it as a stray file of the depot.
            Directory.CreateDirectory(ServerPaths.ToolsDir);
            var fileList = Path.Combine(ServerPaths.ToolsDir, "unity.filelist.txt");
            File.WriteAllText(fileList, @"regex:^RustDedicated_Data[\\/]Managed[\\/][^\\/]+\.dll$");

            var start = new ProcessStartInfo(depotDownloader)
            {
                WorkingDirectory = Path.GetDirectoryName(depotDownloader),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var argument in new[]
            {
                "-app", RustAppId.ToString(), "-branch", "public", "-os", IsWindows ? "windows" : "linux",
                "-osarch", "64", "-dir", ServerPaths.UnityDir, "-filelist", fileList
            })
            {
                start.ArgumentList.Add(argument);
            }

            // The last lines it writes, to say why it failed.
            var lastLines = new Queue<string>();
            DataReceivedEventHandler keep = (sender, e) =>
            {
                if (string.IsNullOrWhiteSpace(e.Data))
                {
                    return;
                }

                lock (lastLines)
                {
                    lastLines.Enqueue(e.Data.Trim());
                    if (lastLines.Count > 5)
                    {
                        lastLines.Dequeue();
                    }
                }
            };

            using (var process = new Process { StartInfo = start })
            {
                process.OutputDataReceived += keep;
                process.ErrorDataReceived += keep;
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit((int)timeout.TotalMilliseconds))
                {
                    process.Kill(true);
                    throw new TimeoutException("DepotDownloader did not finish in " + (int)timeout.TotalMinutes + " minutes");
                }

                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string last;
                    lock (lastLines)
                    {
                        last = lastLines.LastOrDefault() ?? "no output";
                    }

                    throw new InvalidOperationException("DepotDownloader failed with exit code " + process.ExitCode + ": " + last);
                }
            }
        }

        /// <summary>The Managed DLLs of Oxide for Unity, extracted over those from Steam.</summary>
        /// <param name="managed">The RustDedicated_Data/Managed folder in unity/.</param>
        private static void InstallOxideForUnity(string managed)
        {
            var url = OxideForUnity + (IsWindows ? "Oxide.Rust.zip" : "Oxide.Rust-linux.zip");
            using (var client = NewClient())
            {
                // oxidemod.com publishes no hash for its packages: the download is not verified.
                var data = client.GetByteArrayAsync(url).GetAwaiter().GetResult();
                using (var zip = new ZipArchive(new MemoryStream(data)))
                {
                    var entries = zip.Entries
                        .Where(e => e.FullName.Replace('\\', '/').StartsWith(ManagedPrefix, StringComparison.OrdinalIgnoreCase)
                            && e.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                            && e.FullName.Replace('\\', '/').Substring(ManagedPrefix.Length) == e.Name)
                        .ToArray();
                    if (!entries.Any(e => string.Equals(e.Name, "Oxide.References.dll", StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new InvalidOperationException("the Oxide for Unity package has no " + ManagedPrefix + "Oxide.References.dll");
                    }

                    foreach (var entry in entries)
                    {
                        entry.ExtractToFile(Path.Combine(managed, entry.Name), true);
                    }
                }
            }
        }
    }
}
