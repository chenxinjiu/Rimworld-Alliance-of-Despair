using Verse;

namespace DesperateAlliance
{
    public class SettlementSample : IExposable
    {
        public string factionDef;
        public int tick;
        public int count;

        public void ExposeData()
        {
            Scribe_Values.Look(ref factionDef, "factionDef");
            Scribe_Values.Look(ref tick, "tick", 0);
            Scribe_Values.Look(ref count, "count", 0);
        }
    }

    public class AllianceRecord : IExposable
    {
        public string pairDefName;
        public bool active;
        public int startedTick;
        public int recoveryStartTick = -1;
        public int cooldownUntilTick;
        public bool nativeAlly;
        public int lastNativeRetryTick;
        public bool ending;

        public void ExposeData()
        {
            Scribe_Values.Look(ref pairDefName, "pairDefName");
            Scribe_Values.Look(ref active, "active", false);
            Scribe_Values.Look(ref startedTick, "startedTick", 0);
            Scribe_Values.Look(ref recoveryStartTick, "recoveryStartTick", -1);
            Scribe_Values.Look(ref cooldownUntilTick, "cooldownUntilTick", 0);
            Scribe_Values.Look(ref nativeAlly, "nativeAlly", false);
            Scribe_Values.Look(ref lastNativeRetryTick, "lastNativeRetryTick", 0);
            Scribe_Values.Look(ref ending, "ending", false);
        }
    }
}
