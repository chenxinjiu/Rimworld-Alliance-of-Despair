using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace DesperateAlliance
{
    internal static class RimPactsBridge
    {
        private static bool resolved;
        private static bool available;
        private static Type managerType;
        private static MethodInfo registerPersistent;
        private static MethodInfo clearPersistent;

        private static bool nativeResolved;
        private static bool nativeAvailable;
        private static PropertyInfo nativeInstance;
        private static MethodInfo formNpcAlliance;
        private static MethodInfo nativeAllyOf;
        private static MethodInfo findWarBetween;
        private static MethodInfo playerAtWarWith;
        private static MethodInfo endWar;
        private static MethodInfo clearAllyPublic;
        private static MethodInfo rkTruceBreak;
        private static FieldInfo nativeAllyMap;
        private static FieldInfo warsField;
        private static FieldInfo truceUntilField;
        private static MethodInfo truceKeyMethod;
        private static MethodInfo clearJoinAsks;
        private static FieldInfo rkTrucesField;
        private static Type truceType;
        private static FieldInfo truceAfid;
        private static FieldInfo truceBfid;
        private static FieldInfo truceSince;
        private static FieldInfo truceCap;
        private static FieldInfo truceState;
        private static FieldInfo truceWhy;

        private const string OwnTruceWhy = "DesperateAlliance";

        public static bool Available
        {
            get { return Resolve(); }
        }

        private static bool Resolve()
        {
            if (resolved)
            {
                return available;
            }
            resolved = true;
            try
            {
                managerType = Type.GetType("RimPacts.RptTempAllianceManager, RimPacts");
                if (managerType == null)
                {
                    Log.Warning("[DesperateAlliance] RimPacts temp alliance manager not found.");
                    return false;
                }
                registerPersistent = managerType.GetMethod(
                    "RegisterPersistent",
                    new[] { typeof(string), typeof(List<Faction>) });
                clearPersistent = managerType.GetMethod(
                    "ClearPersistent",
                    new[] { typeof(string) });
                available = registerPersistent != null && clearPersistent != null;
                if (!available)
                {
                    Log.Warning("[DesperateAlliance] RimPacts exposed temp alliance API not found.");
                }
            }
            catch (Exception e)
            {
                available = false;
                Log.Error("[DesperateAlliance] RimPacts bridge init failed: " + e);
            }
            return available;
        }

        private static GameComponent ManagerInstance()
        {
            Game game = Current.Game;
            if (game == null || managerType == null)
            {
                return null;
            }
            List<GameComponent> components = game.components;
            for (int i = 0; i < components.Count; i++)
            {
                GameComponent component = components[i];
                if (component != null && component.GetType() == managerType)
                {
                    return component;
                }
            }
            return null;
        }

        public static bool SetTruce(string tag, Faction a, Faction b)
        {
            if (!Resolve())
            {
                return false;
            }
            try
            {
                GameComponent manager = ManagerInstance();
                if (manager == null)
                {
                    return false;
                }
                registerPersistent.Invoke(manager, new object[] { tag, new List<Faction> { a, b } });
                return true;
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[DesperateAlliance] SetTruce failed: " + e, tag.GetHashCode());
                return false;
            }
        }

        private static bool ResolveNative()
        {
            if (nativeResolved)
            {
                return nativeAvailable;
            }
            nativeResolved = true;
            try
            {
                Type type = Type.GetType("RimPacts.WorldComponent_RimPacts, RimPacts");
                if (type == null)
                {
                    Log.Warning("[DesperateAlliance] RimPacts world component not found.");
                    return false;
                }
                nativeInstance = type.GetProperty(
                    "Instance",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                formNpcAlliance = type.GetMethod(
                    "FormNpcAlliance",
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Faction), typeof(Faction), typeof(bool) },
                    null);
                nativeAllyOf = type.GetMethod("AllyOf", new[] { typeof(Faction) });
                findWarBetween = type.GetMethod("FindWarBetween", new[] { typeof(Faction), typeof(Faction) });
                playerAtWarWith = type.GetMethod("PlayerAtWarWith", new[] { typeof(Faction) });
                Type warPairType = findWarBetween?.ReturnType ?? Type.GetType("RimPacts.WarPair, RimPacts");
                if (warPairType != null)
                {
                    endWar = type.GetMethod(
                        "EndWar",
                        BindingFlags.Instance | BindingFlags.NonPublic,
                        null,
                        new[] { warPairType, typeof(int), typeof(List<string>) },
                        null);
                }
                clearAllyPublic = type.GetMethod(
                    "ClearAllyOfPublic",
                    new[] { typeof(Faction) });
                truceType = Type.GetType("RimPacts.RptRkTruce, RimPacts");
                if (truceType != null)
                {
                    rkTruceBreak = type.GetMethod(
                        "RkTruceBreak",
                        BindingFlags.Instance | BindingFlags.NonPublic,
                        null,
                        new[] { truceType, typeof(string) },
                        null);
                }
                nativeAllyMap = type.GetField(
                    "allyOf",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                warsField = type.GetField(
                    "wars",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                truceUntilField = type.GetField(
                    "truceUntil",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                truceKeyMethod = type.GetMethod(
                    "TruceKey",
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Faction), typeof(Faction) },
                    null);
                rkTrucesField = type.GetField(
                    "rkTruces",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                clearJoinAsks = type.GetMethod(
                    "ClearAllyJoinAsksFor",
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Faction), typeof(Faction), typeof(string) },
                    null);
                if (truceType != null)
                {
                    truceAfid = truceType.GetField("afid");
                    truceBfid = truceType.GetField("bfid");
                    truceSince = truceType.GetField("sinceTick");
                    truceCap = truceType.GetField("capTick");
                    truceState = truceType.GetField("state");
                    truceWhy = truceType.GetField("why");
                }
                nativeAvailable = nativeInstance != null && formNpcAlliance != null
                                  && nativeAllyOf != null && nativeAllyMap != null;
                if (!nativeAvailable)
                {
                    Log.Warning("[DesperateAlliance] RimPacts native alliance API not found.");
                }
            }
            catch (Exception e)
            {
                nativeAvailable = false;
                Log.Error("[DesperateAlliance] native alliance bridge init failed: " + e);
            }
            return nativeAvailable;
        }

        private static object NativeWorld()
        {
            // 战争、停战与同盟是不同接口；即使原生同盟方法缺失，
            // 也不能让其余 RimPacts 桥接功能一起失效。
            ResolveNative();
            return nativeInstance == null ? null : nativeInstance.GetValue(null);
        }

        private static Faction NativeAllyOf(object world, Faction faction)
        {
            try
            {
                return nativeAllyOf.Invoke(world, new object[] { faction }) as Faction;
            }
            catch
            {
                return null;
            }
        }

        public static bool HasNativeAlliance(Faction a, Faction b)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }
            object world = NativeWorld();
            if (world == null)
            {
                return false;
            }
            return NativeAllyOf(world, a) == b || NativeAllyOf(world, b) == a;
        }

        public static bool EnsureNativeAlliance(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || a.defeated || b.defeated)
            {
                return false;
            }
            object world = NativeWorld();
            if (world == null || formNpcAlliance == null || nativeAllyOf == null)
            {
                return false;
            }
            if (NativeAllyOf(world, a) == b && NativeAllyOf(world, b) == a)
            {
                return true;
            }
            if (HasConflictingNativeAlly(a, b))
            {
                return false;
            }
            try
            {
                formNpcAlliance.Invoke(world, new object[] { a, b, false });
                return NativeAllyOf(world, a) == b || NativeAllyOf(world, b) == a;
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[DesperateAlliance] FormNpcAlliance failed: " + e,
                    ("DA_Native_" + a.loadID + "_" + b.loadID).GetHashCode());
                return false;
            }
        }

        public static bool HasConflictingNativeAlly(Faction a, Faction b)
        {
            object world = NativeWorld();
            if (world == null)
            {
                return false;
            }
            Faction allyA = NativeAllyOf(world, a);
            Faction allyB = NativeAllyOf(world, b);
            return (allyA != null && allyA != b)
                   || (allyB != null && allyB != a);
        }

        public static bool BreakNativeAlliance(Faction a, Faction b)
        {
            if (a == null || b == null || a == b)
            {
                return true;
            }
            object world = NativeWorld();
            if (world == null)
            {
                return false;
            }
            try
            {
                bool linked = NativeAllyOf(world, a) == b || NativeAllyOf(world, b) == a;
                if (!linked)
                {
                    return true;
                }
                if (clearAllyPublic != null)
                {
                    if (NativeAllyOf(world, a) == b)
                    {
                        clearAllyPublic.Invoke(world, new object[] { a });
                    }
                    if (NativeAllyOf(world, b) == a)
                    {
                        clearAllyPublic.Invoke(world, new object[] { b });
                    }
                }
                else
                {
                    Dictionary<Faction, Faction> map =
                        nativeAllyMap.GetValue(world) as Dictionary<Faction, Faction>;
                    if (map != null)
                    {
                        if (map.TryGetValue(a, out Faction allyA) && allyA == b)
                        {
                            map.Remove(a);
                        }
                        if (map.TryGetValue(b, out Faction allyB) && allyB == a)
                        {
                            map.Remove(b);
                        }
                    }
                }
                return NativeAllyOf(world, a) != b && NativeAllyOf(world, b) != a;
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[DesperateAlliance] break native alliance failed: " + e,
                    ("DA_NativeBreak_" + a.loadID + "_" + b.loadID).GetHashCode());
                return false;
            }
        }

        public static bool HasWar(Faction a, Faction b)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }
            object world = NativeWorld();
            if (world == null || findWarBetween == null)
            {
                return false;
            }
            try
            {
                return findWarBetween.Invoke(world, new object[] { a, b }) != null;
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] FindWarBetween failed: " + e.Message,
                    "DA_WarFail".GetHashCode());
                return false;
            }
        }

        public static bool IsAtWar(Faction a, Faction b)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }
            if (HasWar(a, b))
            {
                return true;
            }
            try
            {
                return a.HostileTo(b);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsPlayerAtWar(Faction faction)
        {
            Faction player = Faction.OfPlayerSilentFail;
            if (faction == null || player == null || faction == player)
            {
                return false;
            }
            object world = NativeWorld();
            if (world != null && playerAtWarWith != null)
            {
                try
                {
                    if ((bool)playerAtWarWith.Invoke(playerAtWarWith.IsStatic ? null : world,
                        new object[] { faction }))
                    {
                        return true;
                    }
                }
                catch (Exception e)
                {
                    Log.WarningOnce("[DesperateAlliance] PlayerAtWarWith failed: " + e.Message,
                        "DA_PlayerWarFail".GetHashCode());
                }
            }
            return IsAtWar(faction, player);
        }

        public static bool HasExternalWar(Faction faction, Faction partner)
        {
            if (faction == null)
            {
                return false;
            }
            List<Faction> factions = Find.FactionManager.AllFactionsListForReading;
            for (int i = 0; i < factions.Count; i++)
            {
                Faction other = factions[i];
                if (other == null || other == faction || other == partner || other.defeated)
                {
                    continue;
                }
                if (HasWar(faction, other))
                {
                    return true;
                }
            }
            return false;
        }

        public static int RemoveWarBetween(Faction a, Faction b)
        {
            if (a == null || b == null || a == b)
            {
                return 0;
            }
            object world = NativeWorld();
            if (world == null || warsField == null)
            {
                return 0;
            }
            int removed = 0;
            try
            {
                IList wars = warsField.GetValue(world) as IList;
                if (wars == null)
                {
                    return 0;
                }
                int previousTruceUntil = GetNativeTruceUntil(a, b);
                List<object> matchingWars = new List<object>();
                for (int i = 0; i < wars.Count; i++)
                {
                    object war = wars[i];
                    if (war != null && IsWarBetween(war, a, b))
                    {
                        matchingWars.Add(war);
                    }
                }
                try
                {
                    for (int i = 0; i < matchingWars.Count; i++)
                    {
                        object war = matchingWars[i];
                        if (clearJoinAsks != null)
                        {
                            clearJoinAsks.Invoke(clearJoinAsks.IsStatic ? null : world,
                                new object[] { a, b, OwnTruceWhy });
                        }
                        if (endWar != null)
                        {
                            endWar.Invoke(world, new object[] { war, 3, new List<string>() });
                        }
                        if (wars.Contains(war))
                        {
                            wars.Remove(war);
                        }
                        removed++;
                    }
                }
                finally
                {
                    if (matchingWars.Count > 0)
                    {
                        // EndWar 会登记 15 天普通停战；这里恢复结盟前的原值，
                        // 避免解散后仍被这次“假议和”限制重新开战。
                        SetNativeTruceUntil(a, b, previousTruceUntil);
                    }
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] remove war failed: " + e.Message,
                    "DA_WarRemove".GetHashCode());
            }
            return removed;
        }

        private static bool IsWarBetween(object war, Faction a, Faction b)
        {
            if (war == null)
            {
                return false;
            }
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public
                                            | BindingFlags.NonPublic;
                FieldInfo aField = war.GetType().GetField("a", flags);
                FieldInfo bField = war.GetType().GetField("b", flags);
                Faction wa = aField?.GetValue(war) as Faction;
                Faction wb = bField?.GetValue(war) as Faction;
                return (wa == a && wb == b) || (wa == b && wb == a);
            }
            catch
            {
                return false;
            }
        }

        private static int GetNativeTruceUntil(Faction a, Faction b)
        {
            if (truceUntilField == null || truceKeyMethod == null)
            {
                return 0;
            }
            object world = NativeWorld();
            if (world == null)
            {
                return 0;
            }
            try
            {
                object key = truceKeyMethod.Invoke(null, new object[] { a, b });
                IDictionary truces = truceUntilField.GetValue(world) as IDictionary;
                if (truces != null && key != null && truces.Contains(key))
                {
                    return Convert.ToInt32(truces[key]);
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] read native truce failed: " + e.Message,
                    "DA_TruceRead".GetHashCode());
            }
            return 0;
        }

        private static void SetNativeTruceUntil(Faction a, Faction b, int untilTick)
        {
            if (truceUntilField == null || truceKeyMethod == null)
            {
                return;
            }
            object world = NativeWorld();
            if (world == null)
            {
                return;
            }
            try
            {
                object key = truceKeyMethod.Invoke(null, new object[] { a, b });
                IDictionary truces = truceUntilField.GetValue(world) as IDictionary;
                if (truces == null || key == null)
                {
                    return;
                }
                if (untilTick > Find.TickManager.TicksGame)
                {
                    truces[key] = untilTick;
                }
                else
                {
                    truces.Remove(key);
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] restore native truce failed: " + e.Message,
                    "DA_TruceRestore".GetHashCode());
            }
        }

        public static bool EnsureRatkinTruce(Faction a, Faction b, int now)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }
            object world = NativeWorld();
            if (world == null || rkTrucesField == null || truceType == null || truceAfid == null)
            {
                Log.WarningOnce("[DesperateAlliance] RimPacts ratkin truce API not found.",
                    "DA_RkTruceApi".GetHashCode());
                return false;
            }
            try
            {
                IList truces = rkTrucesField.GetValue(world) as IList;
                if (truces == null)
                {
                    return false;
                }
                bool hasExisting = false;
                for (int i = 0; i < truces.Count; i++)
                {
                    object truce = truces[i];
                    if (!IsActiveRatkinTruceBetween(truce, a, b))
                    {
                        continue;
                    }
                    string why = truceWhy?.GetValue(truce) as string;
                    if (why == OwnTruceWhy)
                    {
                        return true;
                    }
                    hasExisting = true;
                }
                if (hasExisting)
                {
                    return true;
                }

                object created = Activator.CreateInstance(truceType);
                truceAfid.SetValue(created, a.loadID);
                truceBfid.SetValue(created, b.loadID);
                truceSince.SetValue(created, now);
                truceCap.SetValue(created, now + 28800000);
                truceState.SetValue(created, 0);
                truceWhy.SetValue(created, OwnTruceWhy);
                truces.Add(created);
                return true;
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] create ratkin truce failed: " + e.Message,
                    "DA_RkTruceAdd".GetHashCode());
                return false;
            }
        }

        public static bool RemoveRatkinTruce(Faction a, Faction b)
        {
            if (a == null || b == null)
            {
                return true;
            }
            // owned=false 可能表示“结盟前已有停战”，也可能是旧存档缺少字段。
            // 两者都继续检查 why：只结束明确属于本 Mod 的条目。
            object world = NativeWorld();
            if (world == null || rkTrucesField == null || truceType == null)
            {
                return false;
            }
            try
            {
                IList truces = rkTrucesField.GetValue(world) as IList;
                if (truces == null)
                {
                    return true;
                }
                bool allBroken = true;
                for (int i = truces.Count - 1; i >= 0; i--)
                {
                    object truce = truces[i];
                    if (!IsActiveRatkinTruceBetween(truce, a, b))
                    {
                        continue;
                    }
                    string why = truceWhy?.GetValue(truce) as string;
                    if (why != OwnTruceWhy)
                    {
                        continue;
                    }
                    if (rkTruceBreak != null)
                    {
                        rkTruceBreak.Invoke(world, new[] { truce, "DesperateAlliance ended" });
                    }
                    else
                    {
                        truceState.SetValue(truce, 1);
                    }
                    if ((int)truceState.GetValue(truce) == 0)
                    {
                        allBroken = false;
                    }
                }
                // 找不到本 Mod 条目时不做任何额外破坏。
                return allBroken;
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] remove ratkin truce failed: " + e.Message,
                    "DA_RkTruceDel".GetHashCode());
                return false;
            }
        }

        private static bool IsActiveRatkinTruceBetween(object truce, Faction a, Faction b)
        {
            if (truce == null || truce.GetType() != truceType)
            {
                return false;
            }
            int afid = (int)truceAfid.GetValue(truce);
            int bfid = (int)truceBfid.GetValue(truce);
            int state = (int)truceState.GetValue(truce);
            return state == 0
                   && ((afid == a.loadID && bfid == b.loadID)
                       || (afid == b.loadID && bfid == a.loadID));
        }

        public static void ClearTruce(string tag)
        {
            if (!Resolve())
            {
                return;
            }
            try
            {
                GameComponent manager = ManagerInstance();
                if (manager != null)
                {
                    clearPersistent.Invoke(manager, new object[] { tag });
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[DesperateAlliance] ClearTruce failed: " + e, tag.GetHashCode() + 17);
            }
        }
    }
}
