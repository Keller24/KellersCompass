using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using UnityEngine;

#pragma warning disable CS0618 // This KeyboardShortcut is the one SPT's settings menu understands.

namespace KellersCompass;

public enum ScreenEdge { Top, Bottom }

/// <summary>
/// A client-only compass strip. It sends nothing over the network: every player in a co-op raid loads the same map, and
/// north comes from the map, so everyone reads the same bearing for the same direction.
/// </summary>
[BepInPlugin("com.keller24.kellerscompass", "Keller's Compass", "1.0.0")]
[BepInDependency("com.bepis.bepinex.configurationmanager", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    internal static ManualLogSource Logger;
    internal static ConfigEntry<bool> Show;
    internal static ConfigEntry<KeyboardShortcut> ToggleKey;
    internal static ConfigEntry<bool> ShowInHideout;
    internal static ConfigEntry<bool> ShowBearing;
    internal static ConfigEntry<ScreenEdge> Edge;
    internal static ConfigEntry<int> Distance;
    internal static ConfigEntry<int> Width;
    internal static ConfigEntry<int> Degrees;
    internal static ConfigEntry<float> Scale;
    internal static ConfigEntry<float> Opacity;
    internal static ConfigEntry<float> Shade;

    public override void Load()
    {
        Logger = Log;
        if (Application.isBatchMode)
        {
            Log.LogInfo("Dedicated host without a screen: the compass stays off.");
            return;
        }

        Show = Config.Bind("1. General", "Show compass", true, "Shows the compass during raids.");
        ToggleKey = Config.Bind("1. General", "Show or hide key", new KeyboardShortcut(KeyCode.F7),
            "Shows or hides the compass.");
        ShowBearing = Config.Bind("1. General", "Show exact bearing", true,
            "Shows the direction you are facing as a number from 000 to 359.");
        ShowInHideout = Config.Bind("1. General", "Show in hideout", false,
            "Also shows the compass in the hideout, which is handy for adjusting its look.");

        Edge = Config.Bind("2. Look", "Screen edge", ScreenEdge.Top, "Which edge of the screen the compass sits at.");
        Distance = Config.Bind("2. Look", "Distance from edge", 10, new ConfigDescription(
            "Gap between the compass and the edge of the screen.", new AcceptableValueRange<int>(0, 400)));
        Width = Config.Bind("2. Look", "Width", 440, new ConfigDescription(
            "How wide the strip is, for a screen 1920 wide.", new AcceptableValueRange<int>(200, 1200)));
        Degrees = Config.Bind("2. Look", "Degrees shown", 120, new ConfigDescription(
            "How much of the full circle is visible at once.", new AcceptableValueRange<int>(60, 180)));
        Scale = Config.Bind("2. Look", "Size", 1f, new ConfigDescription(
            "Makes the whole compass bigger or smaller.", new AcceptableValueRange<float>(0.6f, 2f)));
        Opacity = Config.Bind("2. Look", "Opacity", 0.85f, new ConfigDescription(
            "How solid the compass looks.", new AcceptableValueRange<float>(0.1f, 1f)));
        Shade = Config.Bind("2. Look", "Background shade", 0.3f, new ConfigDescription(
            "Darkens the area behind the strip so it can be read against snow and sky. 0 turns it off.",
            new AcceptableValueRange<float>(0f, 1f)));

        AddComponent<CompassHud>();
        Log.LogInfo("Keller's Compass loaded.");
    }
}
