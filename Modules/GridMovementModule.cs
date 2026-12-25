using StardewModdingAPI;
using StardewValley;

namespace StardewAccessGamepad.Modules;

/// <summary>
/// Keeps Stardew Access's grid movement going while the D-pad is held. It takes the first step itself, but only
/// repeats for keyboard keys. The D-pad is hardcoded there, so it isn't configurable here either.
/// </summary>
internal sealed class GridMovementModule
{
    private static readonly (SButton Button, int Direction)[] Directions =
    {
        (SButton.DPadUp, Game1.up),
        (SButton.DPadRight, Game1.right),
        (SButton.DPadDown, Game1.down),
        (SButton.DPadLeft, Game1.left)
    };

    private readonly StardewAccessBridge _bridge;
    private (SButton Button, int Direction)? _held;

    public GridMovementModule(StardewAccessBridge bridge)
    {
        _bridge = bridge;
    }

    public void Reset() => _held = null;

    /// <summary>Note a new D-pad press, unless another binding already used it.</summary>
    public void HandleInput(InputRouter input)
    {
        foreach (var entry in Directions)
        {
            if (input.WasPressed(entry.Button))
                _held = input.IsConsumed(entry.Button) ? null : entry;
        }
    }

    public void Update(InputRouter input)
    {
        if (_held is not { } held)
            return;
        if (!input.IsHeld(held.Button))
            _held = null;
        else if (Context.CanPlayerMove && Game1.player.controller is null)
            _bridge.ContinueGridMovement(held.Direction);
    }
}
