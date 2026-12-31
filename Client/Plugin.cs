using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace RaidsAreInfinite.Client;

[BepInPlugin("eu.thescrewcollab.raidsareinfinite.client", "RaidsAreInfinite.Client", "1.1.0")]
public class Plugin : BasePlugin
{
    public static new ManualLogSource Log;
    public static ConfigEntry<bool> EnableLogging;
    public static ConfigEntry<float> LogIntervalSeconds;
    public static ConfigEntry<bool> ShowClockInRaid;

    public static void Trace(string message)
    {
        if (EnableLogging != null && EnableLogging.Value)
            Log.LogInfo(message);
    }

    public override void Load()
    {
        Log = base.Log;

        ShowClockInRaid = Config.Bind("Raid", "ShowClockInRaid", true,
            "Show the current system time on the in-raid timer instead of a countdown. The " +
            "timer panel normally stays hidden until the last 10 minutes of a raid, so this " +
            "also forces it visible.");

        EnableLogging = Config.Bind("Logging", "EnableLogging", false,
            "Write detailed trace output to the BepInEx log. Off by default; turn on only when diagnosing.");
        LogIntervalSeconds = Config.Bind("Logging", "LogIntervalSeconds", 5f,
            new ConfigDescription(
                "Minimum seconds between repeats of per-frame trace lines. The map screen updates every " +
                "frame, so unthrottled logging would flood the log.",
                new AcceptableValueRange<float>(0.5f, 60f)));

        try
        {
            var harmony = new Harmony("eu.thescrewcollab.raidsareinfinite.client");
            harmony.PatchAll(typeof(Plugin).Assembly);

            var patched = harmony.GetPatchedMethods().ToList();
            Log.LogInfo($"RaidsAreInfinite.Client loaded. logging={EnableLogging.Value} patches={patched.Count}");
            foreach (var m in patched)
                Log.LogInfo($"  patched: {m.DeclaringType?.FullName}.{m.Name}");
        }
        catch (Exception e)
        {
            Log.LogError($"RaidsAreInfinite.Client FAILED to patch: {e}");
        }
    }
}
