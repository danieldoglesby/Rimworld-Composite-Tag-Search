using RimWorld;
using UnityEngine;
using Verse;

namespace CompositeSearch
{
    internal class CompositeSearchSettings : ModSettings
    {
        public bool verboseLogging;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref verboseLogging, "verboseLogging", false);
        }
    }

    internal class CompositeSearchMod : Mod
    {
        internal static CompositeSearchSettings Settings { get; private set; } = new CompositeSearchSettings();

        public CompositeSearchMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<CompositeSearchSettings>();
        }

        public override string SettingsCategory()
        {
            return "Multi-Tag Search";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("Enable verbose logging", ref Settings.verboseLogging, "Outputs detailed CompositeSearch diagnostics to the RimWorld log.");
            listing.End();
        }
    }
}