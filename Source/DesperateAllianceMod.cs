using UnityEngine;
using Verse;

namespace DesperateAlliance
{
    public class DesperateAllianceSettings : ModSettings
    {
        public bool enabled = true;
        public bool showLetters = true;
        public bool ignoreCivilWarCheck = false;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref enabled, "enabled", true);
            Scribe_Values.Look(ref showLetters, "showLetters", true);
            Scribe_Values.Look(ref ignoreCivilWarCheck, "ignoreCivilWarCheck", false);
            base.ExposeData();
        }
    }

    public class DesperateAllianceMod : Mod
    {
        public static DesperateAllianceSettings Settings;

        public DesperateAllianceMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<DesperateAllianceSettings>();
            Log.Message("[DesperateAlliance] mod class loaded, settings=" + (Settings != null));
        }

        public override string SettingsCategory()
        {
            return "Desperate Alliance";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled(
                "DA_Setting_Enabled".Translate(),
                ref Settings.enabled,
                "DA_Setting_EnabledDesc".Translate());
            listing.CheckboxLabeled(
                "DA_Setting_Letters".Translate(),
                ref Settings.showLetters,
                "DA_Setting_LettersDesc".Translate());
            listing.CheckboxLabeled(
                "DA_Setting_IgnoreCivilWar".Translate(),
                ref Settings.ignoreCivilWarCheck,
                "DA_Setting_IgnoreCivilWarDesc".Translate());
            listing.End();
        }
    }
}
