namespace StardewAccessGamepad.Modules;

/// <summary>Spoken list of status commands. It has no visuals; the router blocks player input while it's open.</summary>
internal sealed class AudioQuickMenuModule
{
    private readonly QuickMenuBindings _keys;
    private readonly StardewAccessBridge _bridge;
    private readonly (string Label, Action Run)[] _items;
    private int _index;

    public bool IsOpen { get; private set; }

    public AudioQuickMenuModule(QuickMenuBindings keys, StardewAccessBridge bridge, PlayerStatus status, TimeSpeedBridge timeSpeed, AutoMeleeBridge autoMelee, EasyFishingBridge easyFishing)
    {
        _keys = keys;
        _bridge = bridge;
        _items = new (string, Action)[]
        {
            ("Health, stamina, time and money", status.ReadAll),
            ("Time, day and season", status.ReadTime),
            ("Location and coordinates", status.ReadLocation),
            ("Repeat last narration", _bridge.RepeatLastSpeech),
            ("Toggle radar", ToggleRadar),
            ("Freeze time", () => _bridge.SayUntracked(timeSpeed.Toggle())),
            ("Toggle auto melee", () => _bridge.SayUntracked(autoMelee.Toggle())),
            ("Toggle easy fishing", () => _bridge.SayUntracked(easyFishing.Toggle()))
        };
    }

    public void Open()
    {
        IsOpen = true;
        _index = 0;
        SayItem("Quick menu. ");
    }

    public void Close()
    {
        IsOpen = false;
        _bridge.SayUntracked("Closed");
    }

    /// <summary>Close without speaking, e.g. because an event or real menu took over.</summary>
    public void Reset() => IsOpen = false;

    public void HandleInput(InputRouter input)
    {
        if (input.Pressed(_keys.Previous))
            Move(-1);
        else if (input.Pressed(_keys.Next))
            Move(1);
        else if (input.Pressed(_keys.Select))
            _items[_index].Run();
        else if (input.Pressed(_keys.Close))
            Close();
    }

    private void Move(int delta)
    {
        _index = (_index + delta + _items.Length) % _items.Length;
        SayItem();
    }

    private void SayItem(string prefix = "")
    {
        _bridge.SayUntracked($"{prefix}{_items[_index].Label}, {_index + 1} of {_items.Length}");
    }

    private void ToggleRadar()
    {
        _bridge.SayUntracked(_bridge.ToggleRadar() switch
        {
            true => "Radar on",
            false => "Radar off",
            null => "Radar is unavailable"
        });
    }
}
