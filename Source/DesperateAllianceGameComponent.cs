using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace DesperateAlliance
{
    public class DesperateAllianceGameComponent : GameComponent
    {
        private const int CheckInterval = 1800;
        private const string LetterFormedLabelKey = "DA_LetterFormedLabel";
        private const string LetterFormedTextKey = "DA_LetterFormedText";
        private const string LetterFormedTextFeudKey = "DA_LetterFormedTextFeud";
        private const string LetterEndedLabelKey = "DA_LetterEndedLabel";
        private const string LetterEndedTextKey = "DA_LetterEndedText";
        private const string LetterEndedTextFeudKey = "DA_LetterEndedTextFeud";

        private List<AllianceRecord> records = new List<AllianceRecord>();
        private List<SettlementSample> settlementSamples = new List<SettlementSample>();
        private Dictionary<string, int> historyStart = new Dictionary<string, int>();
        private readonly Dictionary<string, string> lastLoggedState = new Dictionary<string, string>();

        private static bool Enabled
        {
            get { return DesperateAllianceMod.Settings == null || DesperateAllianceMod.Settings.enabled; }
        }

        private static bool ShowLetters
        {
            get { return DesperateAllianceMod.Settings == null || DesperateAllianceMod.Settings.showLetters; }
        }

        public DesperateAllianceGameComponent(Game game)
        {
            Log.Message("[DesperateAlliance] GameComponent constructed");
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref records, "desperateAllianceRecords", LookMode.Deep);
            Scribe_Collections.Look(ref settlementSamples, "desperateAllianceSamples", LookMode.Deep);
            Scribe_Collections.Look(ref historyStart, "desperateAllianceHistoryStart",
                LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (records == null)
                {
                    records = new List<AllianceRecord>();
                }
                records.RemoveAll(r => r == null || string.IsNullOrEmpty(r.pairDefName));
                if (settlementSamples == null)
                {
                    settlementSamples = new List<SettlementSample>();
                }
                settlementSamples.RemoveAll(s => s == null || string.IsNullOrEmpty(s.factionDef));
                if (historyStart == null)
                {
                    historyStart = new Dictionary<string, int>();
                }
            }
        }

        public override void FinalizeInit()
        {
            if (records == null || !Enabled)
            {
                return;
            }
            int restoredCount = 0;
            for (int i = 0; i < records.Count; i++)
            {
                AllianceRecord record = records[i];
                if (record == null || !record.active || record.ending)
                {
                    continue;
                }
                DesperateAlliancePairDef pairDef =
                    DefDatabase<DesperateAlliancePairDef>.GetNamedSilentFail(record.pairDefName);
                if (pairDef == null)
                {
                    continue;
                }
                Faction a = FindFaction(pairDef.factionDefA);
                Faction b = FindFaction(pairDef.factionDefB);
                if (a == null || b == null || a.defeated || b.defeated)
                {
                    continue;
                }
                int now = Find.TickManager.TicksGame;
                bool restored = RimPactsBridge.SetTruce(TagOf(record.pairDefName), a, b);
                if (pairDef.suspendWarBlock)
                {
                    restored |= RimPactsBridge.EnsureRatkinTruce(a, b, now);
                    ForceAlly(a, b);
                }
                RimPactsBridge.RemoveWarBetween(a, b);
                if (pairDef.useNativeAlliance)
                {
                    bool native = RimPactsBridge.EnsureNativeAlliance(a, b);
                    record.nativeAlly = native || RimPactsBridge.HasNativeAlliance(a, b);
                    if (record.nativeAlly)
                    {
                        record.lastNativeRetryTick = now;
                    }
                }
                if (restored)
                {
                    restoredCount++;
                }
            }
            Log.Message("[DesperateAlliance] FinalizeInit: records=" + records.Count
                + ", restored=" + restoredCount
                + ", pairs=" + DefDatabase<DesperateAlliancePairDef>.AllDefsListForReading.Count
                + ", rimPactsApi=" + RimPactsBridge.Available);
            try
            {
                EvaluateAll();
            }
            catch (Exception e)
            {
                Log.Error("[DesperateAlliance] initial evaluation failed: " + e);
            }
        }

        public override void GameComponentTick()
        {
            if (!Enabled)
            {
                return;
            }
            if (Find.TickManager.TicksGame % CheckInterval != 0)
            {
                return;
            }
            try
            {
                EvaluateAll();
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[DesperateAlliance] evaluation failed: " + e, "DA_EvalError".GetHashCode());
            }
        }

        private void EvaluateAll()
        {
            int now = Find.TickManager.TicksGame;
            List<DesperateAlliancePairDef> pairDefs = DefDatabase<DesperateAlliancePairDef>.AllDefsListForReading;
            for (int i = 0; i < pairDefs.Count; i++)
            {
                DesperateAlliancePairDef pairDef = pairDefs[i];
                if (pairDef == null)
                {
                    continue;
                }
                Faction a = FindFaction(pairDef.factionDefA);
                Faction b = FindFaction(pairDef.factionDefB);
                if (a == null || b == null)
                {
                    Log.WarningOnce(
                        "[DesperateAlliance] faction missing for " + pairDef.defName
                        + " (" + pairDef.factionDefA + " / " + pairDef.factionDefB + ")",
                        pairDef.defName.GetHashCode());
                    continue;
                }
                if (a == b)
                {
                    continue;
                }
                if (a.defeated || b.defeated)
                {
                    AllianceRecord defeatedRecord = FindRecord(pairDef.defName);
                    if (defeatedRecord != null && defeatedRecord.active)
                    {
                        EndAlliance(pairDef, defeatedRecord, a, b, now, false);
                    }
                    continue;
                }

                int settlementsA = CountSettlements(a);
                int settlementsB = CountSettlements(b);
                RecordSample(pairDef.factionDefA, settlementsA, now, pairDef.lossWindowDays);
                RecordSample(pairDef.factionDefB, settlementsB, now, pairDef.lossWindowDays);

                int maxA = WindowMax(pairDef.factionDefA, now, pairDef.lossWindowDays);
                int maxB = WindowMax(pairDef.factionDefB, now, pairDef.lossWindowDays);
                int lossA = Math.Max(0, maxA - settlementsA);
                int lossB = Math.Max(0, maxB - settlementsB);
                int thresholdA = Math.Max(1, (int)Math.Floor(maxA * pairDef.lossFraction));
                int thresholdB = Math.Max(1, (int)Math.Floor(maxB * pairDef.lossFraction));
                bool exceededA = lossA >= thresholdA;
                bool exceededB = lossB >= thresholdB;
                bool ignoreCivilWar = DesperateAllianceMod.Settings != null
                                      && DesperateAllianceMod.Settings.ignoreCivilWarCheck;
                // 存续判定只看 RimPacts 活跃战争：结盟后战争账簿已清除，
                // 即使原版关系仍是 Hostile（仅临时停火），也不会立刻开始解散计时。
                bool mutualWar = !ignoreCivilWar && RimPactsBridge.HasWar(a, b);
                bool playerWarA = RimPactsBridge.IsPlayerAtWar(a);
                bool playerWarB = RimPactsBridge.IsPlayerAtWar(b);
                bool externalWarA = RimPactsBridge.HasExternalWar(a, b) || playerWarA;
                bool externalWarB = RimPactsBridge.HasExternalWar(b, a) || playerWarB;
                // 新同盟必须有外部战争（或测试开关）；同盟存续期间则保留原危机窗口：
                // 双方已停战时，只要 30 天失地峰值仍越线，就继续维持同盟。
                bool canTriggerA = exceededA && (ignoreCivilWar || externalWarA);
                bool canTriggerB = exceededB && (ignoreCivilWar || externalWarB);
                bool crisisA = exceededA && (ignoreCivilWar || !mutualWar || externalWarA);
                bool crisisB = exceededB && (ignoreCivilWar || !mutualWar || externalWarB);

                AllianceRecord record = FindRecord(pairDef.defName);
                LogStateIfChanged(pairDef, record, a, b, settlementsA, settlementsB,
                    maxA, maxB, lossA, lossB, thresholdA, thresholdB,
                    mutualWar, externalWarA, externalWarB, crisisA, crisisB);
                if (record != null && record.active)
                {
                    if (a.defeated || b.defeated)
                    {
                        EndAlliance(pairDef, record, a, b, now, false);
                        continue;
                    }

                    if (record.ending)
                    {
                        EndAlliance(pairDef, record, a, b, now, false);
                        continue;
                    }

                    if (pairDef.suspendWarBlock)
                    {
                        RimPactsBridge.EnsureRatkinTruce(a, b, now);
                        if (a.RelationKindWith(b) != FactionRelationKind.Ally)
                        {
                            ForceAlly(a, b);
                        }
                    }
                    RimPactsBridge.RemoveWarBetween(a, b);

                    if (pairDef.useNativeAlliance
                        && !RimPactsBridge.HasNativeAlliance(a, b)
                        && now - record.lastNativeRetryTick >= GenDate.TicksPerDay)
                    {
                        record.lastNativeRetryTick = now;
                        bool reasserted = RimPactsBridge.EnsureNativeAlliance(a, b);
                        record.nativeAlly = reasserted || RimPactsBridge.HasNativeAlliance(a, b);
                        if (reasserted)
                        {
                            Log.Message("[DesperateAlliance] native alliance re-assert for "
                                + pairDef.defName + " => " + reasserted);
                        }
                    }

                    bool recovered = !crisisA && !crisisB
                                     && HistoryReady(pairDef.factionDefA, now, pairDef.lossWindowDays)
                                     && HistoryReady(pairDef.factionDefB, now, pairDef.lossWindowDays);
                    if (recovered)
                    {
                        if (record.recoveryStartTick < 0)
                        {
                            record.recoveryStartTick = now;
                        }
                        else if (now - record.recoveryStartTick >= pairDef.recoverHoldDays * GenDate.TicksPerDay)
                        {
                            EndAlliance(pairDef, record, a, b, now, true);
                            continue;
                        }
                    }
                    else
                    {
                        record.recoveryStartTick = -1;
                    }

                    if (pairDef.maxAllianceDays > 0
                        && now - record.startedTick >= pairDef.maxAllianceDays * GenDate.TicksPerDay)
                    {
                        EndAlliance(pairDef, record, a, b, now, true);
                    }
                    continue;
                }

                if (record != null && now < record.cooldownUntilTick)
                {
                    continue;
                }

                if (!canTriggerA && !canTriggerB)
                {
                    continue;
                }

                FormAlliance(pairDef, record, a, b, now);
            }
        }

        private void FormAlliance(DesperateAlliancePairDef pairDef, AllianceRecord record,
            Faction a, Faction b, int now)
        {
            if (record == null)
            {
                record = new AllianceRecord { pairDefName = pairDef.defName };
                records.Add(record);
            }
            bool native = false;
            if (pairDef.useNativeAlliance)
            {
                native = RimPactsBridge.EnsureNativeAlliance(a, b);
            }
            bool truce = RimPactsBridge.SetTruce(TagOf(pairDef.defName), a, b);
            bool ratkinTruce = pairDef.suspendWarBlock;
            if (!truce && !native && !ratkinTruce)
            {
                Log.WarningOnce(
                    "[DesperateAlliance] no alliance mechanism available for " + pairDef.defName,
                    pairDef.defName.GetHashCode());
                return;
            }
            // 首次原生结盟可能因仍在交战而失败；战争结束后立即重试，之后由维护逻辑每日重试。
            int warsEnded = RimPactsBridge.RemoveWarBetween(a, b);
            if (pairDef.useNativeAlliance && !native)
            {
                native = RimPactsBridge.EnsureNativeAlliance(a, b);
            }
            if (pairDef.useNativeAlliance && !native)
            {
                Log.WarningOnce(
                    "[DesperateAlliance] native alliance failed for " + pairDef.defName + " (truce only)",
                    pairDef.defName.GetHashCode() + 31);
            }
            record.active = true;
            record.ending = false;
            record.nativeAlly = native;
            record.lastNativeRetryTick = now;
            record.startedTick = now;
            record.recoveryStartTick = -1;

            if (pairDef.suspendWarBlock)
            {
                RimPactsBridge.EnsureRatkinTruce(a, b, now);
                ForceAlly(a, b);
            }

            Log.Message("[DesperateAlliance] formed " + pairDef.defName + ": " + a.Name + " <-> " + b.Name
                + " (native=" + native + ", truce=" + truce + ", warsEnded=" + warsEnded + ")");

            if (ShowLetters)
            {
                string formedTextKey = pairDef.bitterFeud
                    ? LetterFormedTextFeudKey
                    : LetterFormedTextKey;
                Find.LetterStack.ReceiveLetter(
                    LetterFormedLabelKey.Translate(a.Name, b.Name),
                    formedTextKey.Translate(a.Name, b.Name),
                    LetterDefOf.PositiveEvent);
            }
        }

        private void EndAlliance(DesperateAlliancePairDef pairDef, AllianceRecord record,
            Faction a, Faction b, int now, bool sendLetter)
        {
            record.ending = true;
            bool available = a != null && b != null && !a.defeated && !b.defeated;
            bool nativeBroken = true;
            if (pairDef.useNativeAlliance
                && (record.nativeAlly || RimPactsBridge.HasNativeAlliance(a, b)))
            {
                nativeBroken = RimPactsBridge.BreakNativeAlliance(a, b);
            }
            bool ratkinBroken = true;
            if (pairDef.suspendWarBlock)
            {
                ratkinBroken = RimPactsBridge.RemoveRatkinTruce(a, b);
            }
            RimPactsBridge.ClearTruce(TagOf(pairDef.defName));

            if (!nativeBroken || !ratkinBroken)
            {
                if (available)
                {
                    Log.WarningOnce("[DesperateAlliance] alliance cleanup incomplete for "
                        + pairDef.defName + "; will retry. native=" + nativeBroken
                        + ", ratkin=" + ratkinBroken,
                        ("DA_EndRetry_" + pairDef.defName).GetHashCode());
                    return;
                }
                Log.Warning("[DesperateAlliance] alliance cleanup incomplete for defeated/missing pair "
                    + pairDef.defName + "; closing record.");
            }

            ForceHostile(a, b);
            record.active = false;
            record.ending = false;
            record.nativeAlly = false;
            record.recoveryStartTick = -1;
            record.cooldownUntilTick = now + pairDef.cooldownDays * GenDate.TicksPerDay;

            Log.Message("[DesperateAlliance] ended " + pairDef.defName + ": "
                + (a?.Name ?? "?") + " <-> " + (b?.Name ?? "?") + ", letter=" + sendLetter);

            if (sendLetter && ShowLetters && available)
            {
                string endedTextKey = pairDef.bitterFeud
                    ? LetterEndedTextFeudKey
                    : LetterEndedTextKey;
                Find.LetterStack.ReceiveLetter(
                    LetterEndedLabelKey.Translate(a.Name, b.Name),
                    endedTextKey.Translate(a.Name, b.Name),
                    LetterDefOf.NeutralEvent);
            }
        }

        private void LogStateIfChanged(DesperateAlliancePairDef pairDef, AllianceRecord record,
            Faction a, Faction b, int settlementsA, int settlementsB,
            int maxA, int maxB, int lossA, int lossB, int thresholdA, int thresholdB,
            bool mutualWar, bool externalWarA, bool externalWarB, bool crisisA, bool crisisB)
        {
            string signature = settlementsA + "/" + maxA + "/" + thresholdA
                               + "|" + settlementsB + "/" + maxB + "/" + thresholdB
                               + "|" + mutualWar + "|" + externalWarA + externalWarB
                               + "|" + crisisA + crisisB
                               + "|" + (record != null && record.active);
            if (lastLoggedState.TryGetValue(pairDef.defName, out string previous) && previous == signature)
            {
                return;
            }
            lastLoggedState[pairDef.defName] = signature;
            Log.Message("[DesperateAlliance] " + pairDef.defName
                + " | " + a.Name + " settlements=" + settlementsA
                + " max" + pairDef.lossWindowDays + "d=" + maxA
                + " loss=" + lossA + " thr=" + thresholdA
                + " | " + b.Name + " settlements=" + settlementsB
                + " max" + pairDef.lossWindowDays + "d=" + maxB
                + " loss=" + lossB + " thr=" + thresholdB
                + " | mutualWar=" + mutualWar
                + " externalA=" + externalWarA + " externalB=" + externalWarB
                + " crisisA=" + crisisA + " crisisB=" + crisisB
                + " | active=" + (record != null && record.active));
        }

        private static void ForceHostile(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || a.defeated || b.defeated)
            {
                return;
            }
            SetRelationHostile(a, b);
            SetRelationHostile(b, a);

            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map == null || map.attackTargetsCache == null)
                {
                    continue;
                }
                map.attackTargetsCache.Notify_FactionHostilityChanged(a, b);
                map.attackTargetsCache.Notify_FactionHostilityChanged(b, a);
            }
        }

        private static void ForceAlly(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || a.defeated || b.defeated)
            {
                return;
            }
            SetRelation(a, b, FactionRelationKind.Ally, 100);
            SetRelation(b, a, FactionRelationKind.Ally, 100);

            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map == null || map.attackTargetsCache == null)
                {
                    continue;
                }
                map.attackTargetsCache.Notify_FactionHostilityChanged(a, b);
                map.attackTargetsCache.Notify_FactionHostilityChanged(b, a);
            }
        }

        private static void SetRelationHostile(Faction a, Faction b)
        {
            SetRelation(a, b, FactionRelationKind.Hostile, -100);
        }

        private static void SetRelation(Faction a, Faction b, FactionRelationKind kind, int goodwill)
        {
            FactionRelation relation = a.RelationWith(b, true);
            if (relation == null)
            {
                return;
            }
            FactionRelationKind previousKind = relation.kind;
            relation.baseGoodwill = goodwill;
            relation.kind = kind;
            if (previousKind != kind)
            {
                bool sentLetter;
                a.Notify_RelationKindChanged(b, previousKind, false,
                    "DesperateAlliance", GlobalTargetInfo.Invalid, out sentLetter);
            }
        }

        private static int CountSettlements(Faction faction)
        {
            List<Settlement> settlements = Find.WorldObjects.Settlements;
            int count = 0;
            for (int i = 0; i < settlements.Count; i++)
            {
                Settlement settlement = settlements[i];
                if (settlement != null && settlement.Faction == faction)
                {
                    count++;
                }
            }
            return count;
        }

        private static Faction FindFaction(string factionDefName)
        {
            if (string.IsNullOrEmpty(factionDefName))
            {
                return null;
            }
            Faction fallback = null;
            List<Faction> factions = Find.FactionManager.AllFactionsListForReading;
            for (int i = 0; i < factions.Count; i++)
            {
                Faction faction = factions[i];
                if (faction?.def == null || faction.def.defName != factionDefName)
                {
                    continue;
                }
                if (!faction.defeated)
                {
                    return faction;
                }
                if (fallback == null)
                {
                    fallback = faction;
                }
            }
            return fallback;
        }

        private AllianceRecord FindRecord(string pairDefName)
        {
            for (int i = 0; i < records.Count; i++)
            {
                AllianceRecord record = records[i];
                if (record != null && record.pairDefName == pairDefName)
                {
                    return record;
                }
            }
            return null;
        }

        private void RecordSample(string factionDef, int count, int now, int windowDays)
        {
            if (!historyStart.ContainsKey(factionDef))
            {
                historyStart[factionDef] = now;
            }
            SettlementSample last = null;
            for (int i = settlementSamples.Count - 1; i >= 0; i--)
            {
                SettlementSample sample = settlementSamples[i];
                if (sample != null && sample.factionDef == factionDef)
                {
                    last = sample;
                    break;
                }
            }
            if (last == null || last.count != count || now - last.tick >= GenDate.TicksPerDay)
            {
                settlementSamples.Add(new SettlementSample
                {
                    factionDef = factionDef,
                    tick = now,
                    count = count
                });
            }
            int cutoff = now - Math.Max(1, windowDays) * GenDate.TicksPerDay;
            settlementSamples.RemoveAll(s => s == null
                || (s.factionDef == factionDef && s.tick < cutoff));
        }

        private bool HistoryReady(string factionDef, int now, int windowDays)
        {
            return historyStart.TryGetValue(factionDef, out int start)
                   && now - start >= Math.Max(1, windowDays) * GenDate.TicksPerDay;
        }

        private int WindowMax(string factionDef, int now, int windowDays)
        {
            int cutoff = now - Math.Max(1, windowDays) * GenDate.TicksPerDay;
            int max = 0;
            for (int i = 0; i < settlementSamples.Count; i++)
            {
                SettlementSample sample = settlementSamples[i];
                if (sample != null && sample.factionDef == factionDef
                    && sample.tick >= cutoff && sample.count > max)
                {
                    max = sample.count;
                }
            }
            return max;
        }

        private static string TagOf(string pairDefName)
        {
            return "DesperateAlliance_" + pairDefName;
        }
    }
}
