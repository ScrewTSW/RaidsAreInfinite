using System;
using Comfort.Common;
using EFT;
using HarmonyLib;

namespace RaidsAreInfinite.Client;

[HarmonyPatch(typeof(GameWorld), nameof(GameWorld.OnGameStarted))]
public static class InfiniteRaidPatch
{
    private static readonly Il2CppSystem.DateTime FarFuture = new Il2CppSystem.DateTime(2200, 1, 1);

    [HarmonyPostfix]
    public static void Postfix()
    {
        try
        {
            if (!Singleton<AbstractGame>.Instantiated)
            {
                Plugin.Trace("infinite-raid: AbstractGame not instantiated, cannot extend timer");
                return;
            }

            var timer = Singleton<AbstractGame>.Instance.GameTimer;
            if (timer == null)
            {
                Plugin.Trace("infinite-raid: GameTimer was null, raid MAY still end as MIA");
                return;
            }

            var before = timer.SessionTime;
            Il2CppSystem.DateTime startUtc = timer.StartDateTime.HasValue
                ? timer.StartDateTime.Value
                : new Il2CppSystem.DateTime(DateTime.UtcNow.Ticks);

            Il2CppSystem.TimeSpan infinite = FarFuture - startUtc;
            timer.ChangeSessionTime(infinite);

            var panel = UnityEngine.Object.FindObjectOfType<EFT.UI.BattleTimer.MainTimerPanel>();
            if (panel != null && timer.EscapeDateTime.HasValue)
            {
                panel._dateTime = timer.EscapeDateTime.Value;
                Plugin.Trace($"infinite-raid: panel _dateTime re-pointed to {timer.EscapeDateTime.Value.ToString()}");
            }
            else
            {
                Plugin.Trace($"infinite-raid: MainTimerPanel not found (panel={panel != null}), " +
                             "its countdown still targets the ORIGINAL session end");
            }

            Plugin.Trace($"infinite-raid: [{FikaRole.Describe()}] SessionTime " +
                         $"{(before.HasValue ? before.Value.ToString() : "<null>")} -> " +
                         $"{(timer.SessionTime.HasValue ? timer.SessionTime.Value.ToString() : "<null>")} (MIA disarmed)");
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"InfiniteRaidPatch: {e}");
        }
    }
}
