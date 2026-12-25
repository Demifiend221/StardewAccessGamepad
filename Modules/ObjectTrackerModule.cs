using StardewValley;

namespace StardewAccessGamepad.Modules;

/// <summary>Toggleable mode which drives Stardew Access's object tracker from the left stick and shoulder buttons.</summary>
internal sealed class ObjectTrackerModule
{
    private readonly ObjectTrackerBindings _keys;
    private readonly StardewAccessBridge _bridge;
    private readonly DirectionRepeater _stick;

    public bool IsActive { get; private set; }

    public ObjectTrackerModule(ObjectTrackerBindings keys, StardewAccessBridge bridge)
    {
        _keys = keys;
        _bridge = bridge;
        _stick = new DirectionRepeater(keys.Toggle, firstRepeatTicks: 30, repeatTicks: 18,
            (keys.PreviousCategory, () => bridge.CycleObjects(TrackerCycle.Category, back: true)),
            (keys.NextCategory, () => bridge.CycleObjects(TrackerCycle.Category, back: false)),
            (keys.PreviousObject, () => bridge.CycleObjects(TrackerCycle.Object, back: true)),
            (keys.NextObject, () => bridge.CycleObjects(TrackerCycle.Object, back: false)));
    }

    /// <summary>Turn off without speaking.</summary>
    public void Reset() => IsActive = false;

    public void Pause() => _stick.WaitForCenter();

    public void Toggle(InputRouter input)
    {
        if (IsActive)
        {
            Reset();
            _bridge.Say("Object Tracker Off");
            return;
        }

        IsActive = true;
        _stick.WaitForCenter();
        _stick.Block(input);
        Game1.player.Halt();
        _bridge.Say("Object Tracker On");
    }

    /// <summary>Handle a press while the mode is on. Directions are only blocked here, and run by <see cref="Update"/>.</summary>
    public void HandleInput(InputRouter input)
    {
        _stick.Block(input);

        if (input.Pressed(_keys.Exit))
            Toggle(input);
        else if (input.Pressed(_keys.PreviousSameName))
            _bridge.CycleObjects(TrackerCycle.SameName, back: true);
        else if (input.Pressed(_keys.NextSameName))
            _bridge.CycleObjects(TrackerCycle.SameName, back: false);
        else if (input.Pressed(_keys.ReadObject))
            _bridge.ReadSelectedObject();
        else if (input.Pressed(_keys.WalkToObject))
            input.Defer(Walk);
    }

    public void Update(InputRouter input)
    {
        if (IsActive)
            _stick.Update(input);
    }

    private void Walk()
    {
        // return to normal controls, so the object can be used on arrival and the stick can cancel the walk
        if (_bridge.WalkToSelectedObject())
            Reset();
    }
}
