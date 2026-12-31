using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using JsonType;

namespace RaidsAreInfinite.Client;

[HarmonyPatch]
public static class RaidStartTimePatch
{
    public static DateTime PendingStart { get; private set; }

    static bool Prepare()
    {
        if (TargetMethod() == null)
        {
            Plugin.Log.LogError("RaidStartTimePatch: TarkovApplication.LocalGameCreate did not " +
                                "resolve -- raid start time will NOT be applied.");
            return false;
        }
        return true;
    }

    static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(TarkovApplication), "LocalGameCreate");

    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static void Prefix(TarkovApplication __instance, ref TimeAndWeatherSettings timeAndWeather)
    {
        var raidSettings = __instance?._raidSettings;
        try
        {
            if (!FikaRole.IsAuthoritative)
            {
                Plugin.Trace("raid-setup: CLIENT, will take HourOfDay from the host via Fika");
                return;
            }

            string id = raidSettings?.SelectedLocation?.Id;
            if (id == "factory4_day" || id == "factory4_night")
            {
                Plugin.Trace($"raid-setup: {id} is factory, leaving time alone");
                return;
            }

            EDateTime selected = raidSettings?.SelectedDateTime ?? EDateTime.CURR;
            DateTime now = DateTime.Now;
            DateTime start = selected == EDateTime.PAST ? now.AddHours(-12.0) : now;
            PendingStart = start;

            timeAndWeather.HourOfDay = start.Hour;
            timeAndWeather.TimeFlowType = ETimeFlowType.x0_14;

            if (raidSettings != null)
            {
                raidSettings.TimeAndWeatherSettings.HourOfDay = start.Hour;
                raidSettings.TimeAndWeatherSettings.TimeFlowType = ETimeFlowType.x0_14;
            }

            Plugin.Trace($"raid-setup: [HOST] location={id ?? "<null>"} selected={selected} " +
                         $"HourOfDay={start.Hour} timeFlow=x0_14(1f) " +
                         $"start={start:HH:mm:ss} system={now:HH:mm:ss}");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"RaidStartTimePatch: {e}");
        }
    }
}

[HarmonyPatch]
public static class RaidClockPrecisionPatch
{
    static bool Prepare()
    {
        var t = AccessTools.TypeByName("Fika.Core.Main.GameMode.CoopGame");
        if (t == null)
        {
            Plugin.Log.LogInfo("RaidClockPrecisionPatch: Fika not present, skipping.");
            return false;
        }
        if (TargetMethod() == null)
        {
            Plugin.Log.LogError("RaidClockPrecisionPatch: CoopGame found but Create() did not " +
                                "resolve -- raid minutes/seconds will NOT be applied.");
            return false;
        }
        return true;
    }

    static MethodBase TargetMethod()
    {
        var t = AccessTools.TypeByName("Fika.Core.Main.GameMode.CoopGame");
        return t == null ? null : AccessTools.Method(t, "Create");
    }

    [HarmonyPostfix]
    public static void Postfix(Il2CppSystem.Object __result)
    {
        try
        {
            if (!FikaRole.IsAuthoritative)
            {
                Plugin.Trace("raid-clock: CLIENT, using the host's HourOfDay and synced clock");
                return;
            }

            DateTime start = RaidStartTimePatch.PendingStart;
            if (start == default)
            {
                Plugin.Trace("raid-clock: no PendingStart captured, leaving Fika's value");
                return;
            }

            var game = __result?.TryCast<AbstractGame>();
            if (game == null)
            {
                Plugin.Trace($"raid-clock: Create returned {__result?.GetIl2CppType()?.Name ?? "null"}, " +
                             "not an AbstractGame -- cannot reach GameDateTime");
                return;
            }

            var gdt = game.GameDateTime;
            if (gdt == null)
            {
                Plugin.Trace("raid-clock: GameDateTime not reachable, leaving Fika's value");
                return;
            }

            Il2CppSystem.DateTime current = gdt.Calculate();
            Il2CppSystem.DateTime seeded = new Il2CppSystem.DateTime(
                current.Year, current.Month, current.Day,
                start.Hour, start.Minute, start.Second, start.Millisecond);

            if (gdt.Locked)
            {
                Plugin.Trace("raid-clock: LOCKED, reset skipped");
                return;
            }

            gdt.Reset(seeded);

            var updated = gdt.Calculate();
            Plugin.Trace($"raid-clock: [HOST] seeded {current.Hour:D2}:{current.Minute:D2}:{current.Second:D2} -> " +
                         $"{updated.Hour:D2}:{updated.Minute:D2}:{updated.Second:D2} " +
                         $"(system={start:HH:mm:ss}) timeFactor={gdt.TimeFactor}");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"RaidClockPrecisionPatch: {e}");
        }
    }
}
