using System;
using EFT;
using EFT.UI.BattleTimer;
using HarmonyLib;

namespace RaidsAreInfinite.Client;

[HarmonyPatch(typeof(TimerPanel), nameof(TimerPanel.SetTimerText))]
public static class RaidTimerPatch
{
    private static float _lastTrace;
    private static bool _loggedOtherPanel;

    [HarmonyPrefix]
    public static void Prefix(TimerPanel __instance, ref Il2CppSystem.TimeSpan timeSpan)
    {
        if (!Plugin.ShowClockInRaid.Value) return;

        if (__instance.TryCast<MainTimerPanel>() == null)
        {
            if (!_loggedOtherPanel)
            {
                _loggedOtherPanel = true;
                Plugin.Trace($"timer: leaving {__instance.GetType().Name} alone (not the raid timer)");
            }
            return;
        }

        try
        {
            Il2CppSystem.TimeSpan countdown = timeSpan;

            var world = Comfort.Common.Singleton<GameWorld>.Instance;
            var raidClock = world?.GameDateTime;
            if (raidClock != null)
            {
                timeSpan = raidClock.Calculate().TimeOfDay;
            }
            else
            {
                var nowTod = DateTime.Now.TimeOfDay;
                timeSpan = new Il2CppSystem.TimeSpan(nowTod.Ticks);
            }

            if (Plugin.EnableLogging.Value &&
                UnityEngine.Time.unscaledTime - _lastTrace >= Plugin.LogIntervalSeconds.Value)
            {
                _lastTrace = UnityEngine.Time.unscaledTime;
                Plugin.Trace($"timer: [{FikaRole.Describe()}] wrote {timeSpan.Hours:D2}:{timeSpan.Minutes:D2}:{timeSpan.Seconds:D2} " +
                             $"(raidClock={(raidClock != null ? "yes" : "NO-fallback-to-system")}, " +
                             $"system={DateTime.Now:HH:mm:ss}, vanilla countdown={countdown.ToString()})");
            }
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"RaidTimerPatch: {e}");
        }
    }
}
