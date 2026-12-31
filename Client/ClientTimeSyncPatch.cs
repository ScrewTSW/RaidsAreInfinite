using System;
using System.Reflection;
using EFT;
using HarmonyLib;

namespace RaidsAreInfinite.Client;

[HarmonyPatch]
public static class ClientTimeSyncPatch
{
    private static float _lastTrace;

    static bool Prepare()
    {
        var t = AccessTools.TypeByName("Fika.Core.Main.GameMode.BaseGameController");
        if (t == null)
        {
            Plugin.Log.LogInfo("ClientTimeSyncPatch: Fika not present, skipping.");
            return false;
        }
        return TargetMethod() != null;
    }

    static MethodBase TargetMethod()
    {
        var t = AccessTools.TypeByName("Fika.Core.Main.GameMode.BaseGameController");
        return t == null ? null : AccessTools.Method(t, "SetClientTime");
    }

    [HarmonyPostfix]
    public static void Postfix(GameDateTime gameDateTime)
    {
        try
        {
            if (gameDateTime == null) return;

            Il2CppSystem.DateTime fromHost = gameDateTime.Calculate();

            bool skyBound = false;
            if (TODSkyProvider.IsAvailable)
            {
                var todTime = TODSkyProvider.Instance?.CurrentTime;
                if (todTime != null && !ReferenceEquals(todTime.GameDateTime, gameDateTime))
                {
                    todTime.GameDateTime = gameDateTime;
                    skyBound = true;
                }
            }

            if (!Plugin.EnableLogging.Value) return;
            if (!skyBound && UnityEngine.Time.unscaledTime - _lastTrace < Plugin.LogIntervalSeconds.Value) return;
            _lastTrace = UnityEngine.Time.unscaledTime;

            string sky = "n/a";
            if (TODSkyProvider.IsAvailable && TODSkyProvider.Instance?.CurrentTime?.GameDateTime != null)
            {
                var skyDt = TODSkyProvider.Instance.CurrentTime.GameDateTime.Calculate();
                sky = $"{skyDt.Hour:D2}:{skyDt.Minute:D2}:{skyDt.Second:D2}";
            }

            Plugin.Trace($"time-sync: [{FikaRole.Describe()}] host raid clock {fromHost.Hour:D2}:{fromHost.Minute:D2}:{fromHost.Second:D2} " +
                         $"sky={sky}{(skyBound ? " (BOUND to synced clock)" : "")} " +
                         $"(local system {DateTime.Now:HH:mm:ss}) " +
                         $"timeFactor={gameDateTime.TimeFactor}");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"ClientTimeSyncPatch: {e}");
        }
    }
}
