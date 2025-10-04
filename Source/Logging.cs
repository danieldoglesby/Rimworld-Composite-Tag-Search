using System;
using Verse;

namespace CompositeSearch
{
    internal static class CSLog
    {
        private static bool Verbose => CompositeSearchMod.Settings?.verboseLogging == true;

        public static void Debug(string message)
        {
            if (!Verbose)
            {
                return;
            }

            Log.Message("[CompositeSearch][DEBUG] " + message);
        }

        public static void Info(string message)
        {
            Log.Message("[CompositeSearch] " + message);
        }

        public static void Warn(string message)
        {
            Log.Warning("[CompositeSearch] " + message);
        }

        public static void Error(string message, Exception? ex = null)
        {
            var suffix = ex == null ? string.Empty : "\n" + ex;
            Log.Error("[CompositeSearch] " + message + suffix);
        }
    }
}
