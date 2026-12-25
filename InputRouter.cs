using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewAccessGamepad.Modules;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace StardewAccessGamepad;

/// <summary>Decides which module gets a button press, and hides consumed buttons from the game.</summary>
internal sealed class InputRouter
{
    private static readonly SButton[] ControllerButtons = Enum.GetValues<SButton>().Where(b => b.TryGetController(out _)).Distinct().ToArray();

    private readonly IInputHelper _input;
    private readonly ModConfig _config;
    private readonly QuickInfoModule _info;
    private readonly ObjectTrackerModule _tracker;
    private readonly TileViewerModule _tiles;
    private readonly GridMovementModule _grid;
    private readonly AudioQuickMenuModule _menu;

    private readonly HashSet<SButton> _pressed = new();
    private readonly HashSet<SButton> _consumed = new();
    private readonly Queue<Action> _deferred = new();
    private readonly Gesture[] _gestures;
    private readonly List<Gesture> _pendingGestures = new();
    private int _gestureTicks;
    private bool _replayQueued;

    /// <summary>An action on a button which is either tapped (runs on release) or held (runs after a delay).</summary>
    private sealed record Gesture(KeybindList Binding, bool IsHold, bool NeedsFreePlayer, Action Run);

    public InputRouter(IModHelper helper, ModConfig config, PlayerStatus status, QuickInfoModule info, ObjectTrackerModule tracker, TileViewerModule tiles, GridMovementModule grid, AudioQuickMenuModule menu)
    {
        _input = helper.Input;
        _config = config;
        _info = info;
        _tracker = tracker;
        _tiles = tiles;
        _grid = grid;
        _menu = menu;
        _gestures = new[]
        {
            new Gesture(config.HoldToReadStatus, true, false, status.ReadAll),
            new Gesture(config.HoldToOpenQuickMenu, true, true, OpenQuickMenu),
            new Gesture(config.ObjectTracker.Toggle, false, true, ToggleTracker),
            new Gesture(config.TileActions.Toggle, false, true, ToggleTileActions)
        };
    }

    /// <summary>Whether this tick's press of the button was consumed by this mod.</summary>
    public bool IsConsumed(SButton button) => _consumed.Contains(button);

    /// <summary>Whether this tick's presses include ones passed on by <see cref="Replay"/>.</summary>
    public bool IsReplay { get; private set; }

    /// <summary>Press buttons again for one tick, so that they do what they would have done if they hadn't been consumed.</summary>
    public void Replay(IEnumerable<SButton> buttons)
    {
        _replayQueued = true;
        foreach (SButton button in buttons)
            _input.Press(button);
    }

    public void Reset()
    {
        _deferred.Clear();
        _pendingGestures.Clear();
        _info.Reset();
        _tracker.Reset();
        _tiles.Reset();
        _grid.Reset();
        _menu.Reset();
    }

    /// <summary>
    /// Run an action after this tick's game update. Auto-walks must start this way, since the game and
    /// Stardew Access both treat the button press which started them as a request to stop.
    /// </summary>
    public void Defer(Action action) => _deferred.Enqueue(action);

    /// <summary>
    /// Whether the keybind was completed by this tick's presses; if so its buttons are suppressed unless
    /// <paramref name="consume"/> is false. KeybindList.JustPressed can't be used because SMAPI reports
    /// suppressed buttons (like a blocked stick) as released.
    /// </summary>
    public bool Pressed(KeybindList binding, bool consume = true)
    {
        foreach (Keybind keybind in binding.Keybinds)
        {
            if (!keybind.IsBound || !keybind.Buttons.Any(_pressed.Contains) || !keybind.Buttons.All(IsHeld))
                continue;
            if (consume)
            {
                foreach (SButton button in keybind.Buttons)
                    Consume(button);
            }
            return true;
        }
        return false;
    }

    /// <summary>Whether this specific button was pressed this tick.</summary>
    public bool WasPressed(SButton button) => _pressed.Contains(button);

    /// <summary>Whether the keybind is physically held, even if suppressed.</summary>
    public bool Held(KeybindList binding) => binding.Keybinds.Any(k => k.IsBound && k.Buttons.All(IsHeld));

    public void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        _pressed.Clear();
        _consumed.Clear();
        _pressed.UnionWith(e.Pressed);
        IsReplay = _replayQueued && _pressed.Count > 0;
        if (IsReplay)
            _replayQueued = false;
        if (_pressed.Count == 0 || Game1.textEntry is not null)
            return;

        bool playerFree = IsPlayerFree();

        if (_menu.IsOpen && playerFree)
        {
            if (Pressed(_config.HoldToOpenQuickMenu))
                _menu.Close();
            else
                _menu.HandleInput(this);
            BlockPlayerInput(_pressed);
            return;
        }

        if (playerFree)
        {
            _info.HandleInput(this);
            _pressed.ExceptWith(_consumed); // the modes below may use the same buttons
        }

        bool startedGesture = StartGestures(playerFree);
        if (!playerFree)
            return;

        _tiles.BlockStick(this);
        if (!startedGesture)
        {
            if (_tracker.IsActive)
                _tracker.HandleInput(this);
            else if (_tiles.IsActive)
                _tiles.HandleInput(this);
        }
        _grid.HandleInput(this);
    }

    public void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        bool playerFree = IsPlayerFree();
        if (!playerFree)
        {
            _deferred.Clear();
            _menu.Reset();
            if (Game1.activeClickableMenu is not null)
                Game1.rightStickHoldTime = 0; // else releasing the right stick opens the unnarrated chat box behind the menu
        }
        UpdateGestures(playerFree);
        if (!playerFree || _menu.IsOpen)
        {
            _info.Reset();
            // a direction held in a menu shouldn't carry over
            _tracker.Pause();
            _tiles.Pause();
            _grid.Reset();
            return;
        }

        while (_deferred.TryDequeue(out Action? action))
            action();

        _info.Update(this);
        _tracker.Update(this);
        _tiles.Update(this);
        _grid.Update(this);
    }

    /// <summary>
    /// Whether a direction is held. Analog sticks must be clearly pushed that way: SMAPI reports a stick direction
    /// from 20% deflection, so a slightly diagonal push would otherwise count as two directions.
    /// </summary>
    /// <param name="continuing">Whether the direction already triggered, so that it's only released near the center.</param>
    public bool DirectionHeld(KeybindList binding, bool continuing)
    {
        return binding.Keybinds.Any(k => k.IsBound && k.Buttons.All(b => IsHeld(b) && IsStickPushed(b, continuing)));
    }

    /// <summary>Hide any held buttons of these bindings from the game until they're released.</summary>
    public void BlockHeld(IEnumerable<KeybindList> bindings)
    {
        foreach (SButton button in bindings.SelectMany(b => b.Keybinds).SelectMany(k => k.Buttons))
        {
            if (button != SButton.None && IsHeld(button))
                Consume(button);
        }
    }

    private static bool IsPlayerFree() => Context.IsPlayerFree && Game1.chatBox?.isActive() != true;

    private static bool IsStickPushed(SButton button, bool continuing)
    {
        // read the hardware state, since the game's copy is zeroed while the stick is suppressed
        GamePadThumbSticks sticks = GamePad.GetState(Game1.playerOneIndex).ThumbSticks;
        (Vector2 stick, Vector2 direction) = button switch
        {
            SButton.LeftThumbstickUp => (sticks.Left, new Vector2(0, 1)),
            SButton.LeftThumbstickDown => (sticks.Left, new Vector2(0, -1)),
            SButton.LeftThumbstickLeft => (sticks.Left, new Vector2(-1, 0)),
            SButton.LeftThumbstickRight => (sticks.Left, new Vector2(1, 0)),
            SButton.RightThumbstickUp => (sticks.Right, new Vector2(0, 1)),
            SButton.RightThumbstickDown => (sticks.Right, new Vector2(0, -1)),
            SButton.RightThumbstickLeft => (sticks.Right, new Vector2(-1, 0)),
            SButton.RightThumbstickRight => (sticks.Right, new Vector2(1, 0)),
            _ => (Vector2.Zero, Vector2.Zero)
        };
        if (direction == Vector2.Zero)
            return true; // not a stick

        float along = Vector2.Dot(stick, direction);
        if (continuing)
            return along > 0.3f;
        float across = Math.Abs(direction.X != 0 ? stick.Y : stick.X);
        return along > 0.5f && along > across * 1.5f;
    }

    /*********
    ** Tap and hold
    *********/
    private bool StartGestures(bool playerFree)
    {
        Gesture[] started = _gestures.Where(g => (playerFree || !g.NeedsFreePlayer) && Context.IsWorldReady && Pressed(g.Binding)).ToArray();
        if (started.Length == 0)
            return false;
        _pendingGestures.Clear();
        _pendingGestures.AddRange(started);
        _gestureTicks = 0;
        return true;
    }

    private void UpdateGestures(bool playerFree)
    {
        if (_pendingGestures.Count == 0)
            return;
        _gestureTicks++;
        if (!Context.IsWorldReady)
        {
            _pendingGestures.Clear();
            return;
        }

        bool heldLongEnough = _gestureTicks * 1000 / 60 >= _config.HoldMilliseconds;
        foreach (Gesture gesture in _pendingGestures.ToArray())
        {
            bool held = Held(gesture.Binding);
            if (gesture.IsHold ? held && !heldLongEnough : held)
                continue;

            _pendingGestures.Remove(gesture);
            if (gesture.IsHold != held || (gesture.NeedsFreePlayer && !playerFree))
                continue; // hold released early, or a menu opened meanwhile

            _pendingGestures.Clear();
            gesture.Run();
            return;
        }
    }

    private void OpenQuickMenu()
    {
        _menu.Open();
        BlockPlayerInput(ControllerButtons.Where(IsHeld));
        Game1.player.Halt();
    }

    private void ToggleTracker()
    {
        _tiles.Deactivate();
        _tracker.Toggle(this);
    }

    private void ToggleTileActions()
    {
        _tracker.Reset();
        _tiles.Toggle();
    }

    /// <summary>Whether the button is physically held, even if suppressed.</summary>
    public bool IsHeld(SButton button) => _input.IsDown(button) || _input.IsSuppressed(button);

    private void Consume(SButton button)
    {
        _consumed.Add(button);
        _input.Suppress(button);
    }

    /// <summary>Suppress controller buttons, plus any keyboard key which moves the player.</summary>
    private void BlockPlayerInput(IEnumerable<SButton> buttons)
    {
        foreach (SButton button in buttons.ToArray())
        {
            if (button.TryGetController(out _) || IsMovementKey(button))
                Consume(button);
        }
    }

    private static bool IsMovementKey(SButton button)
    {
        Options options = Game1.options;
        return new[] { options.moveUpButton, options.moveDownButton, options.moveLeftButton, options.moveRightButton }
            .Any(keys => keys.Any(key => key.ToSButton() == button));
    }
}
