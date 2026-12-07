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
        private static FieldInfo nativeAllyMap;
        private static FieldInfo warsField;
        private static MethodInfo clearJoinAsks;
        private static FieldInfo rkTrucesField;
        private static Type truceType;
        private static FieldInfo truceAfid;
        private static FieldInfo truceBfid;
        private static FieldInfo truceSince;
        private static FieldInfo truceCap;
        private static FieldInfo truceState;
        private static FieldInfo truceWhy;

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
                nativeAllyMap = type.GetField(
                    "allyOf",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                warsField = type.GetField(
                    "wars",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                rkTrucesField = type.GetField(
                    "rkTruces",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                clearJoinAsks = type.GetMethod(
                    "ClearAllyJoinAsksFor",
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Faction), typeof(Faction), typeof(string) },
                    null);
                truceType = Type.GetType("RimPacts.RptRkTruce, RimPacts");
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
            return ResolveNative() ? nativeInstance.GetValue(null) : null;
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
            if (world == null)
            {
                return false;
            }
            if (NativeAllyOf(world, a) == b || NativeAllyOf(world, b) == a)
            {
                return true;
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

        public static void BreakNativeAlliance(Faction a, Faction b)
        {
            if (a == null || b == null || a == b)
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
                Dictionary<Faction, Faction> map =
                    nativeAllyMap.GetValue(world) as Dictionary<Faction, Faction>;
                if (map == null)
                {
                    return;
                }
                if (map.TryGetValue(a, out Faction otherA) && otherA == b)
                {
                    map.Remove(a);
                }
                if (map.TryGetValue(b, out Faction otherB) && otherB == a)
                {
                    map.Remove(b);
                }
            }
            catch (Exception e)
            {
                Log.ErrorOnce("[DesperateAlliance] break native alliance failed: " + e,
                    ("DA_NativeBreak_" + a.loadID + "_" + b.loadID).GetHashCode());
            }
        }

        public static bool HasWar(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || findWarBetween == null)
            {
                return false;
            }
            object world = NativeWorld();
            if (world == null)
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

        public static void RemoveWarBetween(Faction a, Faction b)
        {
            if (a == null || b == null || a == b || findWarBetween == null || warsField == null)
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
                object war = findWarBetween.Invoke(world, new object[] { a, b });
                if (war == null)
                {
                    return;
                }
                if (clearJoinAsks != null)
                {
                    clearJoinAsks.Invoke(clearJoinAsks.IsStatic ? null : world,
                        new object[] { a, b, "DesperateAlliance" });
                }
                IList wars = warsField.GetValue(world) as IList;
                if (wars != null)
                {
                    wars.Remove(war);
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] remove war failed: " + e.Message,
                    "DA_WarRemove".GetHashCode());
            }
        }

        public static bool HasRatkinTruce(Faction a, Faction b)
        {
            if (a == null || b == null || rkTrucesField == null || truceType == null)
            {
                return false;
            }
            object world = NativeWorld();
            if (world == null)
            {
                return false;
            }
            try
            {
                IList truces = rkTrucesField.GetValue(world) as IList;
                if (truces == null)
                {
                    return false;
                }
                for (int i = 0; i < truces.Count; i++)
                {
                    object truce = truces[i];
                    if (truce == null || truce.GetType() != truceType)
                    {
                        continue;
                    }
                    int afid = (int)truceAfid.GetValue(truce);
                    int bfid = (int)truceBfid.GetValue(truce);
                    int state = (int)truceState.GetValue(truce);
                    if (state == 0
                        && ((afid == a.loadID && bfid == b.loadID)
                            || (afid == b.loadID && bfid == a.loadID)))
                    {
                        return true;
                    }
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] read ratkin truce failed: " + e.Message,
                    "DA_RkTruceRead".GetHashCode());
            }
            return false;
        }

        public static void EnsureRatkinTruce(Faction a, Faction b, int now)
        {
            if (a == null || b == null || a == b || HasRatkinTruce(a, b))
            {
                return;
            }
            if (rkTrucesField == null || truceType == null || truceAfid == null)
            {
                Log.WarningOnce("[DesperateAlliance] RimPacts ratkin truce API not found.",
                    "DA_RkTruceApi".GetHashCode());
                return;
            }
            object world = NativeWorld();
            if (world == null)
            {
                return;
            }
            try
            {
                object truce = Activator.CreateInstance(truceType);
                truceAfid.SetValue(truce, a.loadID);
                truceBfid.SetValue(truce, b.loadID);
                truceSince.SetValue(truce, now);
                truceCap.SetValue(truce, now + 28800000);
                truceState.SetValue(truce, 0);
                truceWhy.SetValue(truce, "DesperateAlliance");
                IList truces = rkTrucesField.GetValue(world) as IList;
                if (truces != null)
                {
                    truces.Add(truce);
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] create ratkin truce failed: " + e.Message,
                    "DA_RkTruceAdd".GetHashCode());
            }
        }

        public static void RemoveRatkinTruce(Faction a, Faction b)
        {
            if (a == null || b == null || rkTrucesField == null || truceType == null)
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
                IList truces = rkTrucesField.GetValue(world) as IList;
                if (truces == null)
                {
                    return;
                }
                for (int i = truces.Count - 1; i >= 0; i--)
                {
                    object truce = truces[i];
                    if (truce == null || truce.GetType() != truceType)
                    {
                        continue;
                    }
                    int afid = (int)truceAfid.GetValue(truce);
                    int bfid = (int)truceBfid.GetValue(truce);
                    int state = (int)truceState.GetValue(truce);
                    if (state == 0
                        && ((afid == a.loadID && bfid == b.loadID)
                            || (afid == b.loadID && bfid == a.loadID)))
                    {
                        truces.RemoveAt(i);
                    }
                }
            }
            catch (Exception e)
            {
                Log.WarningOnce("[DesperateAlliance] remove ratkin truce failed: " + e.Message,
                    "DA_RkTruceDel".GetHashCode());
            }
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
