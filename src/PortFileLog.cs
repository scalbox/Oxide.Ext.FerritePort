using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// FerritePort's own log, oxide/logs/FerritePort/ferriteport_YYYY-MM-DD.txt: its own
    /// messages, plus the warnings, errors and load lines of Oxide and ModFix, so that one
    /// file holds all that is needed to see what happened.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The day's file stays open while the server runs, so that a line costs one write and not
    /// an open and a close.
    /// </para>
    /// <para>
    /// A file kept open must be checked before every line. On Linux, a file deleted while a
    /// program holds it open disappears from its folder, but the program can go on writing to
    /// it: the lines are accepted without errors and nobody can ever read them. An admin
    /// deleting the log from a panel while the server runs would lose every line after it,
    /// with nothing to say so. Windows does not let an open file be deleted, so there the check
    /// always finds it.
    /// </para>
    /// <para>
    /// The check asks the system whether the file still exists. It reads nothing from the disk
    /// and takes a few microseconds, far less than what Oxide already does for the same line
    /// (formatting it, writing it to its own log and to the console), even when a broken hook
    /// writes an error every frame. Checking at intervals instead would save nothing worth
    /// having and would leave a window in which lines are lost.
    /// </para>
    /// <para>
    /// When the file is gone, it is created again with a line saying it was deleted, and the
    /// line being written goes into it. When no line comes, <see cref="SelfRepair"/> calls
    /// <see cref="Repair"/> to create it again all the same.
    /// </para>
    /// </remarks>
    internal static class PortFileLog
    {
        /// <summary>The start of every log file's name, followed by the day and .txt.</summary>
        private const string FilePrefix = "ferriteport_";

        /// <summary>Taken around every use of the open file: lines come from any thread.</summary>
        private static readonly object Lock = new object();

        /// <summary>The day's file, open for appending; null when closed.</summary>
        private static StreamWriter _writer;

        /// <summary>The day the open file is for, yyyy-MM-dd; a new day opens a new file.</summary>
        private static string _day;

        /// <summary>The path of the open file, checked before every line.</summary>
        private static string _path;

        /// <summary>Removes the files older than the configured days and marks a new start.</summary>
        /// <param name="keepDays">Days of logs to keep, today included; 0 keeps them all.</param>
        /// <param name="header">The text of the start line, between the ===== marks.</param>
        public static void Start(int keepDays, string header)
        {
            lock (Lock)
            {
                try
                {
                    Directory.CreateDirectory(ServerPaths.LogsDir);
                    if (keepDays > 0)
                    {
                        RemoveOlderThan(keepDays);
                    }
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    // Old logs stay: they are removed at a later start.
                }
            }

            Write("Start", "===== " + header + " =====");
        }

        /// <summary>
        /// Deletes the log files whose day, read from the name, is older than the days kept. Files
        /// with another name are left alone.
        /// </summary>
        /// <param name="keepDays">Days of logs to keep, today included; more than 0.</param>
        private static void RemoveOlderThan(int keepDays)
        {
            var oldest = DateTime.Now.Date.AddDays(-(keepDays - 1));
            foreach (var file in Directory.GetFiles(ServerPaths.LogsDir, FilePrefix + "*.txt"))
            {
                var day = Path.GetFileNameWithoutExtension(file).Substring(FilePrefix.Length);
                DateTime date;
                if (DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                    && date < oldest)
                {
                    File.Delete(file);
                }
            }
        }

        /// <summary>Writes one line, into the day's file as it is on disk now.</summary>
        /// <param name="level">The level shown in brackets after the time, such as Info or Warning.</param>
        /// <param name="message">The text of the line; null writes nothing.</param>
        public static void Write(string level, string message)
        {
            lock (Lock)
            {
                WriteLine(level, message);
            }
        }

        /// <summary>
        /// Creates the day's file again if it was deleted, without writing a line of its own:
        /// for the quiet times, when no line comes to notice it.
        /// </summary>
        public static void Repair()
        {
            lock (Lock)
            {
                WriteLine(null, null);
            }
        }

        /// <summary>
        /// Opens the day's file if needed, again when it was deleted (with a line saying so), then
        /// writes the line. Called with the lock held; a failure closes the file, and the next line
        /// opens it again.
        /// </summary>
        /// <param name="level">The level shown in brackets after the time.</param>
        /// <param name="message">The text of the line; null only checks and opens the file.</param>
        private static void WriteLine(string level, string message)
        {
            try
            {
                var now = DateTime.Now;
                var day = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                // Before every line, see the remarks of the class: a deleted file would take
                // the line with it, unseen.
                var deleted = false;
                if (_writer != null && _day == day && !File.Exists(_path))
                {
                    Close();
                    deleted = true;
                }

                if (_writer == null || _day != day)
                {
                    Close();
                    Directory.CreateDirectory(ServerPaths.LogsDir);
                    _path = Path.Combine(ServerPaths.LogsDir, FilePrefix + day + ".txt");
                    _writer = new StreamWriter(new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite),
                        new UTF8Encoding(false)) { AutoFlush = true };
                    _day = day;
                }

                var time = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                if (deleted)
                {
                    _writer.WriteLine(time + " [Start] ===== The log file was deleted while the server ran: opened again =====");
                }

                if (message != null)
                {
                    _writer.WriteLine(time + " [" + level + "] " + message);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // The message is still in Oxide's own log.
                Close();
            }
        }

        /// <summary>Closes the day's file when the server stops; a later line would open it again.</summary>
        public static void Stop()
        {
            lock (Lock)
            {
                Close();
            }
        }

        /// <summary>
        /// Closes the open file, if any, and forgets its day and path. Called with the lock held.
        /// </summary>
        private static void Close()
        {
            try
            {
                if (_writer != null)
                {
                    _writer.Dispose();
                }
            }
            catch (IOException)
            {
                // Nothing more to write anyway.
            }

            _writer = null;
            _day = null;
            _path = null;
        }
    }
}
