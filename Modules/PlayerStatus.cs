using StardewModdingAPI.Utilities;
using StardewValley;

namespace StardewAccessGamepad.Modules;

/// <summary>Speaks the player's status. None of it is kept for "repeat last narration".</summary>
internal sealed class PlayerStatus
{
    private readonly StardewAccessBridge _bridge;

    public PlayerStatus(StardewAccessBridge bridge) => _bridge = bridge;

    private static string Health => $"Health {Game1.player.health} of {Game1.player.maxHealth}, stamina {(int)Game1.player.Stamina} of {Game1.player.MaxStamina}";
    private static string Clock => Game1.getTimeOfDayString(Game1.timeOfDay);
    private static string Money => $"{Game1.player.Money} gold";

    /// <summary>The essentials in one go, most urgent first.</summary>
    public void ReadAll() => _bridge.SayUntracked($"{Health}, {Clock}, {Money}");

    public void ReadHealth() => _bridge.SayUntracked(Health);

    public void ReadMoney() => _bridge.SayUntracked(Money);

    public void ReadTime()
    {
        SDate date = SDate.Now();
        _bridge.SayUntracked($"{Clock}, {date.DayOfWeek} {date.Day} {Game1.CurrentSeasonDisplayName}, year {date.Year}");
    }

    /// <summary>Only the coordinates, since these are checked often.</summary>
    public void ReadCoordinates()
    {
        var tile = Game1.player.TilePoint;
        _bridge.SayUntracked($"{tile.X}, {tile.Y}");
    }

    public void ReadLocation()
    {
        var tile = Game1.player.TilePoint;
        _bridge.SayUntracked($"{Game1.currentLocation.DisplayName}, X {tile.X}, Y {tile.Y}");
    }
}
