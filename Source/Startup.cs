using HarmonyLib;
using Verse;

namespace CompositeSearch
{
    [StaticConstructorOnStartup]
    public static class Startup
    {
        static Startup()
        {
            var harmony = new Harmony("daniel.compositesearch");
            CSLog.Info("Calling Harmony.PatchAll.");
            harmony.PatchAll();
            CSLog.Info("Harmony.PatchAll completed.");

            var verboseState = CompositeSearchMod.Settings?.verboseLogging == true ? "enabled" : "disabled";
            CSLog.Info($"Multi-tag search patches initialised (verbose logging {verboseState}).");
        }
    }
}
