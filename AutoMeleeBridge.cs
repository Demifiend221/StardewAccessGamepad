using System.Reflection;
using StardewModdingAPI;

namespace StardewAccessGamepad;

/// <summary>Flips the same switch as AutoMeleeAttack's hotkey.</summary>
internal sealed class AutoMeleeBridge : OptionalModBridge
{
    private FieldInfo? _enabled;

    public AutoMeleeBridge(IModRegistry registry, IMonitor monitor)
        : base(registry, monitor, "Siweipancc.AutoMeleeAttack", "Auto melee") { }

    protected override bool Connect(Type type)
    {
        _enabled = type.GetField("_enable", AnyInstance);
        return _enabled?.FieldType == typeof(bool);
    }

    protected override string Toggle(object mod)
    {
        bool enable = _enabled!.GetValue(mod) is not true;
        _enabled.SetValue(mod, enable);
        return enable ? "Auto melee on" : "Auto melee off";
    }
}
