using System;
#if OXIDE
using Oxide.Core;
#endif

namespace Oxide.Ext.FerritePort
{
    /// <summary>
    /// Messages in the framework's log (Oxide's or Carbon's), all with the same prefix, and in
    /// FerritePort's own log.
    /// </summary>
    internal static class PortLog
    {
        /// <summary>The prefix of every message in the framework's log.</summary>
        public const string Prefix = "[FerritePort] ";

        /// <summary>An information line, in the framework's log and in FerritePort's own.</summary>
        /// <param name="message">The message, without the prefix.</param>
        public static void Info(string message)
        {
            PortFileLog.Write("Info", message);
#if CARBON
            Carbon.Logger.Log(Prefix + message);
#else
            // The message goes in as an argument: a '{' in a file name must not break the format.
            Interface.Oxide.LogInfo("{0}", Prefix + message);
#endif
        }

        /// <summary>A warning, in the framework's log and in FerritePort's own.</summary>
        /// <param name="message">The message, without the prefix.</param>
        public static void Warning(string message)
        {
            PortFileLog.Write("Warning", message);
#if CARBON
            Carbon.Logger.Warn(Prefix + message);
#else
            Interface.Oxide.LogWarning("{0}", Prefix + message);
#endif
        }

        /// <summary>
        /// An error with its exception: in the framework's log as an exception, in FerritePort's
        /// own with the exception's text under the message.
        /// </summary>
        /// <param name="message">What failed, without the prefix.</param>
        /// <param name="exception">The exception that was caught.</param>
        public static void Error(string message, Exception exception)
        {
            PortFileLog.Write("Error", message + Environment.NewLine + exception);
#if CARBON
            Carbon.Logger.Error(Prefix + message, exception);
#else
            Interface.Oxide.LogException(Prefix + message, exception);
#endif
        }
    }
}
