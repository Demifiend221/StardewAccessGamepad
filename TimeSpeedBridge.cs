using System.Reflection;
using StardewModdingAPI;

namespace StardewAccessGamepad;

/// <summary>Freezes time by calling the method behind TimeSpeed's freeze hotkey.</summary>
internal sealed class TimeSpeedBridge : OptionalModBridge
{
    private MethodInfo? _shouldEnable, _toggleFreeze, _isFrozen;

    public TimeSpeedBridge(IModRegistry registry, IMonitor monitor)
        : base(registry, monitor, "cantorsdust.TimeSpeed", "Time speed") { }

    protected override bool Connect(Type type)
    {
        _shouldEnable = type.GetMethod("ShouldEnable", AnyInstance, null, new[] { typeof(bool) }, null);
        _toggleFreeze = type.GetMethod("ToggleFreeze", AnyInstance, null, new[] { typeof(long?) }, null);
        _isFrozen = type.GetProperty("IsTimeFrozen", AnyInstance)?.GetMethod;
        return _shouldEnable is not null && _toggleFreeze is not null && _isFrozen is not null;
    }

    protected override string Toggle(object mod)
    {
        if (_shouldEnable!.Invoke(mod, new object[] { true }) is not true)
            return "Time can't be frozen right now";
        _toggleFreeze!.Invoke(mod, new object?[] { null });
        if (!Context.IsMainPlayer)
            return "Asked the host to toggle time freeze";
        return _isFrozen!.Invoke(mod, null) is true ? "Time frozen" : "Time resumed";
    }
}
