using System;
using Oxide.Core;

namespace Oxide.Ext.FerritePort
{
    /// <summary>Messages in Oxide's log, all with the same prefix, and in FerritePort's own log.</summary>
    internal static class PortLog
    {
        /// <summary>The prefix of every message in Oxide's log.</summary>
        public const string Prefix = "[FerritePort] ";

        /// <summary>An information line, in Oxide's log and in FerritePort's own.</summary>
        /// <param name="message">The message, without the prefix.</param>
        public static void Info(string message)
        {
            PortFileLog.Write("Info", message);
            // The message goes in as an argument: a '{' in a file name must not break the format.
            Interface.Oxide.LogInfo("{0}", Prefix + message);
        }

        /// <summary>A warning, in Oxide's log and in FerritePort's own.</summary>
        /// <param name="message">The message, without the prefix.</param>
        public static void Warning(string message)
        {
            PortFileLog.Write("Warning", message);
            Interface.Oxide.LogWarning("{0}", Prefix + message);
        }

        /// <summary>
        /// An error with its exception: in Oxide's log as an exception, in FerritePort's own with
        /// the exception's text under the message.
        /// </summary>
        /// <param name="message">What failed, without the prefix.</param>
        /// <param name="exception">The exception that was caught.</param>
        public static void Error(string message, Exception exception)
        {
            PortFileLog.Write("Error", message + Environment.NewLine + exception);
            Interface.Oxide.LogException(Prefix + message, exception);
        }
    }
}
