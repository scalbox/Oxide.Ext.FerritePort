using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Oxide.Core.Logging;

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Reads Oxide's log as it is written, to learn what happened to the files FerritePort saw:
    /// a plugin that does not compile or initialize, an error in one of its hooks, why Ferrite's
    /// fixer refused an extension. Oxide says these things only in its log. Its warnings,
    /// errors and load lines are also copied to FerritePort's own log.
    /// </summary>
    internal sealed class LogWatch : Logger
    {
        /// <summary>Oxide's line for a plugin that does not compile: its name, then the error.</summary>
        private static readonly Regex CompileError = new Regex(@"^Error while compiling (?<name>[^\s:]+)\s*:?\s*(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Oxide's line for a plugin that compiled but failed to initialize.</summary>
        private static readonly Regex InitError = new Regex(@"^(?:Failed to|Could not) initialize plugin '(?<name>.+?) v\d[^']*'(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Oxide's line for a plugin that compiled but whose assembly failed to load.</summary>
        private static readonly Regex AssemblyError = new Regex(@"^Plugin assembly failed to load: (?<name>\S+)(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Oxide's line for a plugin whose compiled DLL failed to load.</summary>
        private static readonly Regex LoadError = new Regex(@"^Error while loading (?<name>[^\s:]+?)\.dll\s*:?\s*(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Oxide's info lines that tell what was loaded: copied to FerritePort's log.</summary>
        private static readonly Regex LoadLine = new Regex(@"^(?:Loaded|Unloaded) (?:plugin|extension) |^Loading (?:Oxide Core|extensions|plugins)", RegexOptions.None);

        /// <summary>Oxide's line for an error in a plugin's hook: the hook, then the plugin.</summary>
        private static readonly Regex HookError =new Regex(@"^Failed to call hook '(?<hook>[^']+)' on plugin '(?<name>.+?) v\d[^']*'(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Oxide's line for a plugin's timer whose callback threw.</summary>
        private static readonly Regex TimerError = new Regex(@"^Failed to run a [\d.,]+ timer in '(?<name>.+?) v\d[^']*'(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>Oxide's line for a plugin's web request callback that threw.</summary>
        private static readonly Regex WebRequestError = new Regex(@"^Web request callback raised an exception in '(?<name>.+?) v\d[^']*' plugin(?<rest>.*)$", RegexOptions.Singleline);

        /// <summary>
        /// The messages written while an extension loads, on the thread that loads it; null when
        /// nothing is being collected.
        /// </summary>
        [ThreadStatic]
        private static List<string> _capture;

        /// <summary>A logger that handles each message as it is written, not from a queue.</summary>
        public LogWatch() : base(true)
        {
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

        /// <summary>A message with its arguments in an array.</summary>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="args">The arguments of the format.</param>
        public override void Write(LogType type, string format, object[] args)
        {
            Handle(type, format, args);
        }

        /// <summary>A message with one argument.</summary>
        /// <typeparam name="T">The type of the argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg">The argument of the format.</param>
        public override void Write<T>(LogType type, string format, T arg)
        {
            Handle(type, format, new object[] { arg });
        }

        /// <summary>A message with two arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        public override void Write<T1, T2>(LogType type, string format, T1 arg1, T2 arg2)
        {
            Handle(type, format, new object[] { arg1, arg2 });
        }

        /// <summary>A message with three arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        /// <param name="arg3">The third argument.</param>
        public override void Write<T1, T2, T3>(LogType type, string format, T1 arg1, T2 arg2, T3 arg3)
        {
            Handle(type, format, new object[] { arg1, arg2, arg3 });
        }

        /// <summary>A message with four arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        /// <param name="arg3">The third argument.</param>
        /// <param name="arg4">The fourth argument.</param>
        public override void Write<T1, T2, T3, T4>(LogType type, string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4)
        {
            Handle(type, format, new object[] { arg1, arg2, arg3, arg4 });
        }

        /// <summary>A message with five arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        /// <param name="arg3">The third argument.</param>
        /// <param name="arg4">The fourth argument.</param>
        /// <param name="arg5">The fifth argument.</param>
        public override void Write<T1, T2, T3, T4, T5>(LogType type, string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5)
        {
            Handle(type, format, new object[] { arg1, arg2, arg3, arg4, arg5 });
        }

        /// <summary>A message with six arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        /// <param name="arg3">The third argument.</param>
        /// <param name="arg4">The fourth argument.</param>
        /// <param name="arg5">The fifth argument.</param>
        /// <param name="arg6">The sixth argument.</param>
        public override void Write<T1, T2, T3, T4, T5, T6>(LogType type, string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6)
        {
            Handle(type, format, new object[] { arg1, arg2, arg3, arg4, arg5, arg6 });
        }

        /// <summary>A message with seven arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <typeparam name="T7">The type of the seventh argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        /// <param name="arg3">The third argument.</param>
        /// <param name="arg4">The fourth argument.</param>
        /// <param name="arg5">The fifth argument.</param>
        /// <param name="arg6">The sixth argument.</param>
        /// <param name="arg7">The seventh argument.</param>
        public override void Write<T1, T2, T3, T4, T5, T6, T7>(LogType type, string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7)
        {
            Handle(type, format, new object[] { arg1, arg2, arg3, arg4, arg5, arg6, arg7 });
        }

        /// <summary>A message with eight arguments.</summary>
        /// <typeparam name="T1">The type of the first argument.</typeparam>
        /// <typeparam name="T2">The type of the second argument.</typeparam>
        /// <typeparam name="T3">The type of the third argument.</typeparam>
        /// <typeparam name="T4">The type of the fourth argument.</typeparam>
        /// <typeparam name="T5">The type of the fifth argument.</typeparam>
        /// <typeparam name="T6">The type of the sixth argument.</typeparam>
        /// <typeparam name="T7">The type of the seventh argument.</typeparam>
        /// <typeparam name="T8">The type of the eighth argument.</typeparam>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="arg1">The first argument.</param>
        /// <param name="arg2">The second argument.</param>
        /// <param name="arg3">The third argument.</param>
        /// <param name="arg4">The fourth argument.</param>
        /// <param name="arg5">The fifth argument.</param>
        /// <param name="arg6">The sixth argument.</param>
        /// <param name="arg7">The seventh argument.</param>
        /// <param name="arg8">The eighth argument.</param>
        public override void Write<T1, T2, T3, T4, T5, T6, T7, T8>(LogType type, string format, T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8)
        {
            Handle(type, format, new object[] { arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8 });
        }

        /// <summary>
        /// Handles one message: copies Oxide's warnings, errors and load lines to FerritePort's log;
        /// while an extension loads, collects them; otherwise records in the status the plugin that
        /// failed to compile, initialize or load, the hook, timer or web request callback that
        /// failed, and the errors that name an extension FerritePort changed. Never throws.
        /// </summary>
        /// <param name="type">The level of the message.</param>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="args">The arguments of the format, or null.</param>
        private static void Handle(LogType type, string format, object[] args)
        {
            // A logger must never throw: Oxide would log the failure, and come back here.
            try
            {
                if (type != LogType.Warning && type != LogType.Error && type != LogType.Info)
                {
                    return;
                }

                var message = Format(format, args);
                // FerritePort's own messages are already in its log.
                if (string.IsNullOrEmpty(message) || message.StartsWith(PortLog.Prefix, StringComparison.Ordinal))
                {
                    return;
                }

                if (type == LogType.Info)
                {
                    // Of Oxide's info lines, only those that tell what was loaded.
                    if (LoadLine.IsMatch(message))
                    {
                        PortFileLog.Write("Oxide", message);
                    }

                    return;
                }

                PortFileLog.Write("Oxide " + type, message);

                var capture = _capture;
                if (capture != null)
                {
                    capture.Add(FirstLine(message));
                    return;
                }

                Match match;
                if ((match = CompileError.Match(message)).Success)
                {
                    StatusBoard.Failed(StatusBoard.Plugins, match.Groups["name"].Value + ".cs",
                        "failed to compile: " + FirstLine(match.Groups["rest"].Value));
                }
                else if ((match = InitError.Match(message)).Success)
                {
                    StatusBoard.Failed(StatusBoard.Plugins, StatusBoard.PluginFile(match.Groups["name"].Value),
                        "failed to initialize" + Detail(match.Groups["rest"].Value));
                }
                else if ((match = AssemblyError.Match(message)).Success)
                {
                    StatusBoard.Failed(StatusBoard.Plugins, match.Groups["name"].Value + ".cs", "compiled, but its assembly failed to load");
                }
                else if ((match = LoadError.Match(message)).Success)
                {
                    StatusBoard.Failed(StatusBoard.Plugins, match.Groups["name"].Value + ".cs",
                        "failed to load: " + FirstLine(match.Groups["rest"].Value));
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

                if (type == LogType.Error)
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

        /// <summary>Formats a message with its arguments, in the invariant culture.</summary>
        /// <param name="format">The message, a composite format string.</param>
        /// <param name="args">The arguments of the format, or null.</param>
        /// <returns>
        /// The formatted message, or <paramref name="format"/> as it is when it cannot be formatted.
        /// </returns>
        private static string Format(string format, object[] args)
        {
            if (format == null || args == null || args.Length == 0)
            {
                return format;
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        /// <summary>The detail that follows a plugin's name in Oxide's line, for the status.</summary>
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
