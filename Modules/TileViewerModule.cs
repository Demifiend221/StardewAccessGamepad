using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace StardewAccessGamepad.Modules;

/// <summary>Browses tiles with the right stick at any time, plus a toggleable mode where the face buttons act on the browsed tile.</summary>
internal sealed class TileViewerModule
{
    private readonly TileActionBindings _keys;
    private readonly StardewAccessBridge _bridge;
    private readonly DirectionRepeater _stick;

    public TileViewerModule(TileBrowserBindings browse, TileActionBindings actions, StardewAccessBridge bridge)
    {
        _keys = actions;
        _bridge = bridge;
        _stick = new DirectionRepeater(actions.Toggle, firstRepeatTicks: 24, repeatTicks: 12,
            (browse.Up, () => bridge.MoveTileCursor(new Point(0, -1))),
            (browse.Down, () => bridge.MoveTileCursor(new Point(0, 1))),
            (browse.Left, () => bridge.MoveTileCursor(new Point(-1, 0))),
            (browse.Right, () => bridge.MoveTileCursor(new Point(1, 0))));
    }

    /// <summary>Whether the face buttons act on the browsed tile.</summary>
    public bool IsActive { get; private set; }

    public void Reset() => IsActive = false;

    public void Pause() => _stick.WaitForCenter();

    /// <summary>Hide the browsing stick from the game, which would move the mouse with it.</summary>
    public void BlockStick(InputRouter input) => _stick.Block(input);

    public void Update(InputRouter input) => _stick.Update(input);

    public void Toggle()
    {
        if (!IsActive)
        {
            Enter();
            return;
        }
        Deactivate();
        _bridge.Say("Tile Actions Off");
    }

    /// <summary>Turn off without speaking, because another mode takes over.</summary>
    public void Deactivate()
    {
        if (IsActive)
            _bridge.StopTileWalk();
        Reset();
    }

    /// <summary>Handle a press while the mode is on.</summary>
    public void HandleInput(InputRouter input)
    {
        if (input.Pressed(_keys.Exit))
        {
            Toggle();
            return;
        }

        if (input.Pressed(_keys.SnapToPlayer))
            SnapToPlayer();
        else if (input.Pressed(_keys.Interact, consume: false))
            Interact(input);
        else if (input.Pressed(_keys.UseTool, consume: false))
            UseTool(input);
    }

    private void Enter()
    {
        if (!_bridge.HasTileViewer)
        {
            _bridge.Say("Tile cursor is unavailable");
            return;
        }
        IsActive = true;
        _bridge.Say("Tile Actions On");
    }

    private void SnapToPlayer()
    {
        if (!_bridge.SnapTileCursorToPlayer())
        {
            _bridge.Say("Can't reset the tile cursor");
            return;
        }
        Vector2 tile = Game1.player.Tile;
        string name = _bridge.DescribeTile(tile).Trim(' ', ','); // an unnamed tile is described as ", "
        _bridge.Say(name.Length == 0 ? $"Your position, {tile.X}, {tile.Y}" : $"Your position, {name}, {tile.X}, {tile.Y}");
    }

    private void Interact(InputRouter input)
    {
        if (FaceViewedTile(_keys.Interact, input, out Point offset))
            return;

        input.Pressed(_keys.Interact); // consume it, since the vanilla action would hit the faced tile instead
        if (!Context.CanPlayerMove)
            return;
        bool inReach = Math.Abs(offset.X) <= 1 && Math.Abs(offset.Y) <= 1;
        if (inReach && Game1.tryToCheckAt(Game1.player.Tile + offset.ToVector2(), Game1.player))
            return;
        if (offset == Point.Zero)
            _bridge.Say("Nothing to interact with here");
        else
            input.Defer(_bridge.WalkToViewedTile);
    }

    private void UseTool(InputRouter input)
    {
        if (FaceViewedTile(_keys.UseTool, input, out _))
            return;

        input.Pressed(_keys.UseTool);
        if (Context.CanPlayerMove)
            _bridge.Say("Out of reach. Stand directly next to the tile.");
    }

    /// <summary>
    /// If the viewed tile is directly beside the player, face it and trigger the matching vanilla button. When the
    /// binding is the vanilla button itself it's left unsuppressed, so charging tools and gifting work natively.
    /// </summary>
    private bool FaceViewedTile(KeybindList binding, InputRouter input, out Point offset)
    {
        offset = Point.Zero;
        if (!Context.CanPlayerMove || _bridge.GetViewedTile() is not { } viewed)
            return false;

        offset = (viewed - Game1.player.Tile).ToPoint();
        if (Math.Abs(offset.X) + Math.Abs(offset.Y) != 1)
            return false;

        Game1.player.faceDirection(offset switch
        {
            { Y: -1 } => Game1.up,
            { X: 1 } => Game1.right,
            { Y: 1 } => Game1.down,
            _ => Game1.left
        });

        bool isTool = ReferenceEquals(binding, _keys.UseTool);
        SButton vanilla = isTool ? SButton.ControllerX : SButton.ControllerA;
        if (!input.WasPressed(vanilla))
        {
            input.Pressed(binding);
            if (isTool)
                Game1.pressUseToolButton();
            else
                Game1.tryToCheckAt(viewed, Game1.player);
        }
        return true;
    }
}
