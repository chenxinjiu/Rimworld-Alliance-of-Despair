using Verse;

namespace DesperateAlliance
{
    public class DesperateAlliancePairDef : Def
    {
        public string factionDefA;
        public string factionDefB;
        public bool useNativeAlliance = true;
        public bool suspendWarBlock;
        public bool bitterFeud;

        public float lossFraction = 0.25f;
        public int lossWindowDays = 30;
        public int recoverHoldDays = 2;
        public int maxAllianceDays = 0;
        public int cooldownDays = 10;
    }
}
