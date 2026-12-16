using System;
using System.IO;
using System.Threading;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// While the server runs, puts back what was deleted by hand: the data/FerritePort folder,
    /// config/FerritePort.json (with the options in use), status.txt, the day's log file, the
    /// Unity assemblies and DepotDownloader, and on Carbon Oxide for Ferrite's assemblies
    /// (downloaded again in the background). On Oxide it also moves into oxide/extensions the
    /// extensions an updater wrote into Oxide's folder (StrayExtensions). The fixed
    /// copies, their reports and the cache are made again at each file's next load: they can
    /// only be made from the file Oxide is loading.
    /// </summary>
    internal static class SelfRepair
    {
        /// <summary>How often the files are checked.</summary>
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

        /// <summary>The timer that runs the check; null when stopped.</summary>
        private static Timer _timer;

        /// <summary>1 while a check runs: a check slower than the interval is not doubled.</summary>
        private static int _checking;

        /// <summary>Whether the failing checks were logged already: once, not every 30 s.</summary>
        private static bool _failureLogged;

        /// <summary>Starts checking, every 30 s from now.</summary>
        public static void Start()
        {
            _timer = new Timer(_ => Check(), null, Interval, Interval);
        }

        /// <summary>Stops checking: the server is stopping.</summary>
        public static void Stop()
        {
            var timer = _timer;
            _timer = null;
            if (timer != null)
            {
                timer.Dispose();
            }
        }

        /// <summary>
        /// One check: puts back data/FerritePort, the config, the day's log, status.txt and the Unity
        /// assemblies when they are missing. Skipped when the previous check is still running.
        /// </summary>
        private static void Check()
        {
            if (Interlocked.Exchange(ref _checking, 1) == 1)
            {
                return;
            }

            try
            {
                if (!Directory.Exists(ServerPaths.WorkDir))
                {
                    Directory.CreateDirectory(ServerPaths.WorkDir);
                    PortLog.Warning("data/FerritePort was deleted: made again. The fixed copies and the cache are made again "
                        + "at each file's next load");
                }

                // Writes the file again when it is missing, and reads it again when it changed.
                _ = PortConfig.Current;
                PortFileLog.Repair();
                if (!File.Exists(StatusBoard.StatusFile))
                {
                    StatusBoard.Save();
                    if (File.Exists(StatusBoard.StatusFile))
                    {
                        PortLog.Info("data/FerritePort/status.txt was deleted: written again");
                    }
                }

                UnityAssemblies.Repair();
#if CARBON
                OxidePackage.Repair();
#else
                StrayExtensions.MoveAll(true);
#endif
                _failureLogged = false;
            }
            catch (Exception exception)
            {
                // Once, not every 30 seconds: the next check tries again anyway.
                if (!_failureLogged)
                {
                    _failureLogged = true;
                    PortLog.Warning("Could not check FerritePort's files (" + exception.Message + "): trying again in "
                        + (int)Interval.TotalSeconds + " s");
                }
            }
            finally
            {
                Interlocked.Exchange(ref _checking, 0);
            }
        }
    }
}
