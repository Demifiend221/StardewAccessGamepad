using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace StardewAccessGamepad.Modules;

/// <summary>
/// Speaks status while a modifier is held and another button is pressed. The modifier is hidden from the game at first,
/// and only passed on when it's released quickly without being used, so its normal action still works as a tap.
/// </summary>
internal sealed class QuickInfoModule
{
    private readonly QuickInfoBindings _keys;
    private readonly int _maxTapTicks;
    private readonly (KeybindList Key, Action Run)[] _items;

    private SButton[]? _heldModifier;
    private int _heldTicks;
    private bool _used;

    public QuickInfoModule(QuickInfoBindings keys, int holdMilliseconds, PlayerStatus status)
    {
        _keys = keys;
        _maxTapTicks = holdMilliseconds * 60 / 1000;
        _items = new (KeybindList, Action)[]
        {
            (keys.Health, status.ReadHealth),
            (keys.Time, status.ReadTime),
            (keys.Money, status.ReadMoney),
            (keys.Coordinates, status.ReadCoordinates)
        };
    }

    /// <summary>Forget a held modifier without passing it on.</summary>
    public void Reset() => _heldModifier = null;

    public void HandleInput(InputRouter input)
    {
        if (!input.IsReplay && input.Pressed(_keys.Modifier))
        {
            _heldModifier = _keys.Modifier.Keybinds.First(k => k.IsBound && k.Buttons.All(input.IsHeld)).Buttons;
            _heldTicks = 0;
            _used = false;
        }
        if (_heldModifier is null)
            return;

        foreach (var (key, run) in _items)
        {
            if (!input.Pressed(key))
                continue;
            _used = true;
            run();
            return;
        }
    }

    public void Update(InputRouter input)
    {
        if (_heldModifier is null)
            return;
        _heldTicks++;
        if (_heldModifier.All(input.IsHeld))
            return;

        if (!_used && _heldTicks <= _maxTapTicks)
            input.Replay(_heldModifier);
        _heldModifier = null;
    }
}
