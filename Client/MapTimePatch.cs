using System;
using EFT;
using EFT.UI.Matchmaker;
using HarmonyLib;
using JsonType;

namespace RaidsAreInfinite.Client;

[HarmonyPatch(typeof(LocationConditionsPanel), nameof(LocationConditionsPanel.UpdateConditions))]
public static class MapTimePatch
{
    private static bool _isFactory;
    private static float _lastTrace;

    [HarmonyPatch(typeof(LocationConditionsPanel), nameof(LocationConditionsPanel.Set))]
    [HarmonyPostfix]
    public static void TrackFactory(RaidSettings raidSettings, bool takeFromCurrent)
    {
        string id = raidSettings?.SelectedLocation?.Id;
        _isFactory = id == "factory4_day" || id == "factory4_night";
        Plugin.Trace($"Set: location={id ?? "<null>"} isFactory={_isFactory} " +
                     $"takeFromCurrent={takeFromCurrent} selected={raidSettings?.SelectedDateTime}");
    }

    [HarmonyPostfix]
    public static void Postfix(LocationConditionsPanel __instance)
    {
        if (_isFactory) return;

        try
        {
            string vanilla = __instance._currentPhaseTime?.text;

            DateTime now = DateTime.Now;
            string written;

            if (__instance._takeFromCurrent)
            {
                written = now.ToString("HH:mm:ss");
                __instance._currentPhaseTime.SetMonospaceText(written);
                if (__instance._nextPhaseTime != null)
                    __instance._nextPhaseTime.SetMonospaceText(now.AddHours(-12.0).ToString("HH:mm:ss"));
            }
            else
            {
                DateTime shown = __instance._selectedDateTime == EDateTime.CURR ? now : now.AddHours(-12.0);
                written = shown.ToString("HH:mm:ss");
                __instance._currentPhaseTime.SetMonospaceText(written);
            }

            if (Plugin.EnableLogging.Value &&
                UnityEngine.Time.unscaledTime - _lastTrace >= Plugin.LogIntervalSeconds.Value)
            {
                _lastTrace = UnityEngine.Time.unscaledTime;
                Plugin.Trace($"UpdateConditions: takeFromCurrent={__instance._takeFromCurrent} " +
                             $"selected={__instance._selectedDateTime} vanillaShowed={vanilla} " +
                             $"weWrote={written} system={now:HH:mm:ss}");
            }
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"MapTimePatch: {e}");
        }
    }
}
