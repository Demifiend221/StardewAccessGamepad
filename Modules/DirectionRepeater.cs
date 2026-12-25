using StardewModdingAPI.Utilities;

namespace StardewAccessGamepad.Modules;

/// <summary>Runs an action when a direction (usually a stick) is pushed, and repeats it while held.</summary>
internal sealed class DirectionRepeater
{
    private readonly KeybindList _stickClick;
    private readonly (KeybindList Key, Action Run)[] _directions;
    private readonly int _firstRepeatTicks;
    private readonly int _repeatTicks;

    private (KeybindList Key, Action Run)? _current;
    private int _repeatIn;
    private bool _waitForCenter;

    /// <param name="stickClick">The button which clicks this stick. Clicking tends to tilt it, so tilt is ignored meanwhile.</param>
    public DirectionRepeater(KeybindList stickClick, int firstRepeatTicks, int repeatTicks, params (KeybindList Key, Action Run)[] directions)
    {
        _stickClick = stickClick;
        _firstRepeatTicks = firstRepeatTicks;
        _repeatTicks = repeatTicks;
        _directions = directions;
    }

    /// <summary>Ignore the directions until they've been released.</summary>
    public void WaitForCenter()
    {
        _current = null;
        _waitForCenter = true;
    }

    /// <summary>Hide held directions from the game.</summary>
    public void Block(InputRouter input) => input.BlockHeld(_directions.Select(d => d.Key));

    public void Update(InputRouter input)
    {
        Block(input);

        if (input.Held(_stickClick))
            WaitForCenter();
        if (_waitForCenter)
        {
            _waitForCenter = input.Held(_stickClick) || _directions.Any(d => input.DirectionHeld(d.Key, continuing: true));
            return;
        }

        if (_current is { } current && input.DirectionHeld(current.Key, continuing: true))
        {
            if (--_repeatIn > 0)
                return;
            _repeatIn = _repeatTicks;
            current.Run();
            return;
        }

        _current = null;
        foreach (var direction in _directions)
        {
            if (!input.DirectionHeld(direction.Key, continuing: false))
                continue;
            _current = direction;
            _repeatIn = _firstRepeatTicks;
            direction.Run();
            return;
        }
    }
}
