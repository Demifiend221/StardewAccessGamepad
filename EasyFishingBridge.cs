using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;

namespace StardewAccessGamepad;

/// <summary>
/// Turns Eidee Easy Fishing on or off. It has no switch of its own, so its event handlers are skipped while it's off;
/// that restores normal fishing without touching its settings.
/// </summary>
internal sealed class EasyFishingBridge : OptionalModBridge
{
    private static bool _isOff;
    private readonly string _harmonyId;

    public EasyFishingBridge(IModRegistry registry, IMonitor monitor, string modId)
        : base(registry, monitor, "net.eidee.stardew_valley.easy_fishing", "Easy fishing")
    {
        _harmonyId = $"{modId}.EasyFishing";
    }

    protected override bool Connect(Type type)
    {
        MethodInfo? menuChanged = type.GetMethod("OnMenuChanged", AnyInstance);
        MethodInfo? updateTicked = type.GetMethod("OnUpdateTicked", AnyInstance);
        if (menuChanged is null || updateTicked is null)
            return false;

        var harmony = new Harmony(_harmonyId);
        var prefix = new HarmonyMethod(typeof(EasyFishingBridge), nameof(RunWhenOn));
        harmony.Patch(menuChanged, prefix);
        harmony.Patch(updateTicked, prefix);
        return true;
    }

    protected override string Toggle(object mod)
    {
        _isOff = !_isOff;
        return _isOff ? "Easy fishing off" : "Easy fishing on";
    }

    private static bool RunWhenOn() => !_isOff;
}
