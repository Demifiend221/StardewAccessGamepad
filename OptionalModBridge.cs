using System.Reflection;
using StardewModdingAPI;

namespace StardewAccessGamepad;

/// <summary>Base for optional integrations with mods which have no public API, so their internals are found once by reflection.</summary>
internal abstract class OptionalModBridge
{
    protected const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private readonly IModRegistry _registry;
    private readonly IMonitor _monitor;
    private readonly string _modId;
    private readonly string _spokenName;
    private object? _mod;

    protected OptionalModBridge(IModRegistry registry, IMonitor monitor, string modId, string spokenName)
    {
        _registry = registry;
        _monitor = monitor;
        _modId = modId;
        _spokenName = spokenName;
    }

    /// <summary>Find the mod, if it's installed. Call on GameLaunched.</summary>
    public void Initialize()
    {
        try
        {
            if (_registry.Get(_modId) is not { } info)
                return;

            // SMAPI's mod metadata holds the mod instance, but doesn't expose it through IModInfo
            object? mod = info.GetType().GetProperty("Mod", AnyInstance)?.GetValue(info);
            if (mod is not null && Connect(mod.GetType()))
                _mod = mod;
            else
                _monitor.Log($"{info.Manifest.Name} is installed, but this version isn't supported; its quick menu item is disabled.", LogLevel.Warn);
        }
        catch (Exception ex)
        {
            _monitor.Log($"Couldn't connect to {_modId}: {ex}", LogLevel.Warn);
        }
    }

    /// <summary>Run the toggle and return the message to speak.</summary>
    public string Toggle()
    {
        if (_mod is null)
            return $"{_spokenName} unavailable";
        try
        {
            return Toggle(_mod);
        }
        catch (Exception ex)
        {
            _monitor.Log($"{_modId} call failed: {ex}", LogLevel.Warn);
            return $"{_spokenName} unavailable";
        }
    }

    /// <summary>Cache the members to use, and return whether they were all found.</summary>
    protected abstract bool Connect(Type type);

    protected abstract string Toggle(object mod);
}
