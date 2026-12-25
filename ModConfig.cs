using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace StardewAccessGamepad;

public sealed class ModConfig
{
    /// <summary>
    /// Hold to speak health, stamina, time and money. Works in menus and dialogue too, once a save is loaded.
    /// </summary>
    public KeybindList HoldToReadStatus { get; set; } = new(SButton.LeftStick);

    /// <summary>Hold to open the quick menu; press again to close it.</summary>
    public KeybindList HoldToOpenQuickMenu { get; set; } = new(SButton.RightStick);

    /// <summary>How long a "hold" binding must be held. Shorter presses count as taps.</summary>
    public int HoldMilliseconds { get; set; } = 500;

    public QuickInfoBindings QuickInfo { get; set; } = new();
    public ObjectTrackerBindings ObjectTracker { get; set; } = new();
    public TileBrowserBindings TileBrowser { get; set; } = new();
    public TileActionBindings TileActions { get; set; } = new();
    public QuickMenuBindings QuickMenu { get; set; } = new();

    /// <summary>
    /// Controller buttons added to Stardew Access's own menu keybinds while the game runs.
    /// The key is a KeybindList property name from Stardew Access's config.json; use "None" to disable an entry.
    /// </summary>
    public Dictionary<string, KeybindList> StardewAccessMenuKeys { get; set; } = new()
    {
        ["PrimaryInfoKey"] = new(SButton.RightStick)
    };
}

/// <summary>Status readouts while the modifier is held.</summary>
public sealed class QuickInfoBindings
{
    /// <summary>Hold this, then press one of the others. A tap still does the button's normal action, when it's released.</summary>
    public KeybindList Modifier { get; set; } = new(SButton.LeftShoulder);
    public KeybindList Health { get; set; } = new(SButton.ControllerA);
    public KeybindList Time { get; set; } = new(SButton.ControllerB);
    public KeybindList Money { get; set; } = new(SButton.ControllerX);
    public KeybindList Coordinates { get; set; } = new(SButton.ControllerY);
}

public sealed class ObjectTrackerBindings
{
    /// <summary>Tap to turn tracker mode on or off.</summary>
    public KeybindList Toggle { get; set; } = new(SButton.LeftStick);
    public KeybindList PreviousCategory { get; set; } = new(SButton.LeftThumbstickUp);
    public KeybindList NextCategory { get; set; } = new(SButton.LeftThumbstickDown);
    public KeybindList PreviousObject { get; set; } = new(SButton.LeftThumbstickLeft);
    public KeybindList NextObject { get; set; } = new(SButton.LeftThumbstickRight);
    /// <summary>Step through the objects which share the selected object's name, e.g. each tree.</summary>
    public KeybindList PreviousSameName { get; set; } = new(SButton.LeftShoulder);
    public KeybindList NextSameName { get; set; } = new(SButton.RightShoulder);
    public KeybindList ReadObject { get; set; } = new(SButton.ControllerA);
    /// <summary>Walk to the object, and return to normal controls if a path was found.</summary>
    public KeybindList WalkToObject { get; set; } = new(SButton.ControllerX);
    public KeybindList Exit { get; set; } = new(SButton.ControllerB);
}

/// <summary>Moves the tile cursor. Always available while walking around.</summary>
public sealed class TileBrowserBindings
{
    public KeybindList Up { get; set; } = new(SButton.RightThumbstickUp);
    public KeybindList Down { get; set; } = new(SButton.RightThumbstickDown);
    public KeybindList Left { get; set; } = new(SButton.RightThumbstickLeft);
    public KeybindList Right { get; set; } = new(SButton.RightThumbstickRight);
}

/// <summary>Mode where the face buttons act on the browsed tile.</summary>
public sealed class TileActionBindings
{
    /// <summary>Tap to turn the mode on or off.</summary>
    public KeybindList Toggle { get; set; } = new(SButton.RightStick);
    /// <summary>Check/talk/harvest the tile if within reach, otherwise walk to it.</summary>
    public KeybindList Interact { get; set; } = new(SButton.ControllerA);
    /// <summary>Face the tile and use the held tool or item on it.</summary>
    public KeybindList UseTool { get; set; } = new(SButton.ControllerX);
    public KeybindList SnapToPlayer { get; set; } = new(SButton.ControllerY);
    public KeybindList Exit { get; set; } = new(SButton.ControllerB);
}

public sealed class QuickMenuBindings
{
    public KeybindList Previous { get; set; } = KeybindList.Parse("DPadUp, LeftThumbstickUp");
    public KeybindList Next { get; set; } = KeybindList.Parse("DPadDown, LeftThumbstickDown");
    public KeybindList Select { get; set; } = new(SButton.ControllerA);
    public KeybindList Close { get; set; } = new(SButton.ControllerB);
}
