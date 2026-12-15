using System.Linq;
using System.Reflection;

namespace Oxide.Ext.FerritePort
{
    /// <summary>What this build is: its version, the engines it carries, the framework it is for.</summary>
    internal static class PortInfo
    {
        /// <summary>The framework this DLL is built for, as the log and the status name it.</summary>
#if CARBON
        public const string Framework = "Carbon";
#else
        public const string Framework = "Oxide";
#endif

        /// <summary>The version of the DLL as MAJOR.MINOR.PATCH, which the release build takes from the git tag.</summary>
        public static string VersionText
        {
            get
            {
                var version = typeof(PortInfo).Assembly.GetName().Version;
                return version.Major + "." + version.Minor + "." + version.Build;
            }
        }

        /// <summary>The version of rust-ferrite-port the engines come from, written by the build.</summary>
        public static string EnginesVersion
        {
            get
            {
                var attribute = typeof(PortInfo).Assembly
                    .GetCustomAttributes<AssemblyMetadataAttribute>()
                    .FirstOrDefault(a => a.Key == "EnginesVersion");
                return attribute != null ? attribute.Value : "unknown";
            }
        }
    }
}
