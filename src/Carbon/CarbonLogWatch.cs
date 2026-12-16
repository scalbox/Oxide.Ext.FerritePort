using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Reads Carbon's log as it is written, to learn what happened to the files FerritePort saw:
    /// a plugin that does not compile, an error in one of its hooks, why Ferrite's fixer refused
    /// an extension. Carbon says these things only in its log, and calls Logger's callbacks for
    /// every line it writes. Its warnings, errors and load lines are also copied to FerritePort's
    /// own log.
    /// </summary>
    internal static class CarbonLogWatch
    {
        /// <summary>Carbon's first line for a plugin that does not compile; the errors follow.</summary>
        private static readonly Regex CompileFailed = new Regex(@"^Failed compiling '(?<name>[^']+)'", RegexOptions.Singleline);

        /// <summary>Carbon's line for a plugin whose compilation threw.</summary>
        private static readonly Regex CompileThrew = new Regex(@"^Failed to compile '(?<name>[^']+)': ?(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>The first error under <see cref="CompileFailed"/>: "  1. text [CS0000]".</summary>
        private static readonly Regex FirstError = new Regex(@"^\s*1\.\s+(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>
        /// Carbon's line for an error in a plugin's hook: the hook, then the plugin, then the
        /// hook's id in brackets ("Failed to call internal hook 'OnNewSave' on plugin 'MyPlugin
        /// v1.0.0' [2815160424]").
        /// </summary>
        private static readonly Regex HookError = new Regex(@"^Failed to call (?:internal )?hook '(?<hook>[^']+)' on plugin '(?<name>.+?) v\d[^']*'(?:\s*\[\d+\])?(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>
        /// Carbon's line for a plugin's timer whose callback threw; the plugin is named by its
        /// title ("Timer of 5s has failed in 'My Plugin v1.0.0 by Me' [callback]").
        /// </summary>
        private static readonly Regex TimerError = new Regex(@"^Timer of [\d.,]+s has failed in '(?<name>.+?) v\d[^']*'(?:\s*\[callback\])?(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>
        /// Carbon's line for a plugin's web request callback that threw; the plugin is named by
        /// its title, as for timers, and a number in brackets follows ("... in 'My Plugin v1.0.0
        /// by Me' plugin [0]").
        /// </summary>
        private static readonly Regex WebRequestError = new Regex(@"^Web request callback raised an exception in '(?<name>.+?) v\d[^']*' plugin(?:\s*\[\d+\])?(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Carbon's info lines that tell what was loaded: copied to FerritePort's log.</summary>
        private static readonly Regex LoadLine = new Regex(@"^(?:Loaded|Unloaded|Preloaded) (?:plugin|extension|package) |^Loading package ", RegexOptions.None);

        /// <summary>
        /// The messages written while an extension loads, on the thread that loads it; null when
        /// nothing is being collected.
        /// </summary>
        [ThreadStatic]
        private static List<string> _capture;

        /// <summary>The plugin whose compile errors are being listed, or null.</summary>
        private static string _failing;

        /// <summary>The callbacks added to Carbon's Logger, removed again at shutdown.</summary>
        private static Action<string, Exception, int> _onError;

        /// <summary>See <see cref="_onError"/>.</summary>
        private static Action<string, int> _onWarning;

        /// <summary>See <see cref="_onError"/>.</summary>
        private static Action<string, int> _onNotice;

        /// <summary>Adds the callbacks to Carbon's Logger.</summary>
        public static void Start()
        {
            _onError = (message, exception, verbosity) => Handle("Error", message, exception);
            _onWarning = (message, verbosity) => Handle("Warning", message, null);
            _onNotice = (message, verbosity) => Handle("Info", message, null);
            Carbon.Logger.OnErrorCallback += _onError;
            Carbon.Logger.OnWarningCallback += _onWarning;
            Carbon.Logger.OnNoticeCallback += _onNotice;
        }

        /// <summary>Removes the callbacks, when the server shuts down.</summary>
        public static void Stop()
        {
            Carbon.Logger.OnErrorCallback -= _onError;
            Carbon.Logger.OnWarningCallback -= _onWarning;
            Carbon.Logger.OnNoticeCallback -= _onNotice;
        }

        /// <summary>Starts collecting the warnings and errors of this thread.</summary>
        public static void BeginCapture()
        {
            _capture = new List<string>();
        }

        /// <summary>The first warning or error collected so far, or null.</summary>
        /// <returns>The first line of that message, or null when nothing was collected.</returns>
        public static string Captured()
        {
            var capture = _capture;
            return capture != null && capture.Count > 0 ? capture[0] : null;
        }

        /// <summary>Stops collecting on this thread: its messages are handled as usual again.</summary>
        public static void EndCapture()
        {
            _capture = null;
        }

        /// <summary>
        /// Handles one message: copies Carbon's warnings, errors and load lines to FerritePort's
        /// log; while an extension loads, collects them; otherwise records in the status the
        /// plugin that failed to compile, the hook, timer or web request callback that failed, and
        /// the errors that name an extension FerritePort changed. Never throws.
        /// </summary>
        /// <param name="level">Info, Warning or Error.</param>
        /// <param name="message">The message as Carbon wrote it.</param>
        /// <param name="exception">The exception Carbon passed with an error, or null.</param>
        private static void Handle(string level, string message, Exception exception)
        {
            // A callback must never throw: Carbon would log the failure, and come back here.
            try
            {
                if (string.IsNullOrEmpty(message) || message.StartsWith(PortLog.Prefix, StringComparison.Ordinal))
                {
                    return;
                }

                message = WithException(message, exception);

                if (level == "Info")
                {
                    if (message.StartsWith(FerritePortCarbon.ShutdownLine, StringComparison.Ordinal))
                    {
                        FerritePortCarbon.MarkStopping();
                    }

                    // Of Carbon's info lines, only those that tell what was loaded.
                    if (LoadLine.IsMatch(message))
                    {
                        PortFileLog.Write("Carbon", message);
                    }

                    return;
                }

                PortFileLog.Write("Carbon " + level, message);

                var capture = _capture;
                if (capture != null)
                {
                    capture.Add(FirstLine(message));
                    return;
                }

                Match match;
                var failing = _failing;
                _failing = null;
                if (failing != null && (match = FirstError.Match(message)).Success)
                {
                    StatusBoard.Failed(StatusBoard.Plugins, failing, "failed to compile: " + FirstLine(match.Groups["rest"].Value));
                }
                else if ((match = CompileFailed.Match(message)).Success)
                {
                    _failing = PluginFile(match.Groups["name"].Value);
                    StatusBoard.Failed(StatusBoard.Plugins, _failing, "failed to compile");
                }
                else if ((match = CompileThrew.Match(message)).Success)
                {
                    StatusBoard.Failed(StatusBoard.Plugins, PluginFile(match.Groups["name"].Value),
                        "failed to compile: " + FirstLine(match.Groups["rest"].Value));
                }
                else if ((match = HookError.Match(message)).Success)
                {
                    StatusBoard.RuntimeError(StatusBoard.Plugins, StatusBoard.PluginFile(match.Groups["name"].Value),
                        "hook " + match.Groups["hook"].Value + Detail(match.Groups["rest"].Value));
                }
                else if ((match = TimerError.Match(message)).Success)
                {
                    StatusBoard.RuntimeError(StatusBoard.Plugins, StatusBoard.PluginFile(match.Groups["name"].Value),
                        "timer" + Detail(match.Groups["rest"].Value));
                }
                else if ((match = WebRequestError.Match(message)).Success)
                {
                    StatusBoard.RuntimeError(StatusBoard.Plugins, StatusBoard.PluginFile(match.Groups["name"].Value),
                        "web request callback" + Detail(match.Groups["rest"].Value));
                }

                if (level == "Error")
                {
                    // Extensions have no hooks of their own: an error that names one of those
                    // FerritePort changed (its assembly or namespace, in the stack trace) counts.
                    foreach (var extension in StatusBoard.ChangedExtensions())
                    {
                        if (message.IndexOf(extension + ".", StringComparison.Ordinal) >= 0)
                        {
                            StatusBoard.RuntimeError(StatusBoard.Extensions, extension + ".dll", FirstLine(message));
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Only this message is not looked at.
            }
        }

        /// <summary>
        /// The message as Oxide writes it: Carbon passes the exception apart from the message,
        /// where Oxide puts its type and text after the message and its stack trace under it.
        /// The status then shows the same error on both, and the stack trace names the extension
        /// an error comes from.
        /// </summary>
        /// <param name="message">The message as Carbon wrote it.</param>
        /// <param name="exception">The exception Carbon passed with it, or null.</param>
        /// <returns>The message, followed by the exception when there is one.</returns>
        private static string WithException(string message, Exception exception)
        {
            if (exception == null)
            {
                return message;
            }

            while (exception is TargetInvocationException && exception.InnerException != null)
            {
                exception = exception.InnerException;
            }

            var text = message + " (" + exception.GetType().Name + ": " + exception.Message + ")";
            return string.IsNullOrEmpty(exception.StackTrace) ? text : text + Environment.NewLine + exception.StackTrace;
        }

        /// <summary>The file name of a plugin Carbon names, with .cs.</summary>
        /// <param name="name">The name in Carbon's line, with or without .cs.</param>
        /// <returns>The name with .cs.</returns>
        private static string PluginFile(string name)
        {
            return name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ? name : name + ".cs";
        }

        /// <summary>The detail that follows a plugin's name in Carbon's line, for the status.</summary>
        /// <param name="rest">The text after the name.</param>
        /// <returns>": " and its first line, without the punctuation around it; or empty.</returns>
        private static string Detail(string rest)
        {
            var line = FirstLine(rest).Trim(' ', ':', '(', ')');
            return line.Length > 0 ? ": " + line : string.Empty;
        }

        /// <summary>The first line of a message that is not blank, trimmed, cut at 300 characters.</summary>
        /// <param name="text">The message, or null.</param>
        /// <returns>That line, with "..." when it was cut; empty when there is none.</returns>
        private static string FirstLine(string text)
        {
            var line = (text ?? string.Empty)
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .FirstOrDefault(l => l.Length > 0) ?? string.Empty;
            return line.Length > 300 ? line.Substring(0, 300) + "..." : line;
        }
    }
}
