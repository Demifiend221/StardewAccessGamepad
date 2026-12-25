using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace StardewAccessGamepad;

/// <summary>What the object tracker steps through. Values match Stardew Access's ObjectTracker.CycleType.</summary>
internal enum TrackerCycle
{
    Category = 0,
    Object = 1,
    SameName = 2
}

/// <summary>The only place which touches Stardew Access: public API first, cached reflection second. See API_MAP.md.</summary>
internal sealed class StardewAccessBridge
{
    private const string AccessModId = "shoaib.stardewaccess";
    private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static Func<SButton, bool> IsConsumed = _ => false;

    private readonly IModHelper _helper;
    private readonly IMonitor _monitor;
    private readonly string _harmonyId;
    private readonly HashSet<string> _loggedErrors = new();
    private readonly Dictionary<PropertyInfo, (KeybindList Original, KeybindList Extended)> _menuKeys = new();

    private IStardewAccessApi? _api;

    // main class
    private PropertyInfo? _config, _screenReader, _spokenBuffer, _bufferCount, _bufferItem, _radarEnabled, _wrapLists;
    private MethodInfo? _sayExcluded, _toggleRadar, _tileName;

    // object tracker
    private PropertyInfo? _trackerInstance;
    private FieldInfo? _selectedObject;
    private MethodInfo? _cycle, _scan, _readObject, _walkToObject;
    private object[]? _cycleTypes;
    private object? _tracker;

    // tile viewer
    private PropertyInfo? _viewerInstance;
    private MethodInfo? _moveCursor, _viewingTile, _walkToTile, _stopWalkToTile;
    private FieldInfo? _viewingOffset, _offsetLock;
    private MemberInfo? _isTileWalking;
    private object? _viewer;

    // grid movement
    private PropertyInfo? _gridActive, _gridOverride, _gridSpeed;
    private MethodInfo? _gridInstance, _gridStep;
    private FieldInfo? _gridMoving, _gridWarping, _gridTimer;
    private object? _grid;

    public StardewAccessBridge(IModHelper helper, IMonitor monitor, string harmonyId)
    {
        _helper = helper;
        _monitor = monitor;
        _harmonyId = harmonyId;
    }

    /*********
    ** Setup
    *********/
    /// <summary>Resolve and cache every member once. Call on GameLaunched.</summary>
    public void Initialize(Func<SButton, bool> isConsumed)
    {
        IsConsumed = isConsumed;

        try
        {
            _api = _helper.ModRegistry.GetApi<IStardewAccessApi>(AccessModId);
        }
        catch (Exception ex)
        {
            _monitor.Log($"Couldn't map the Stardew Access API: {ex}", LogLevel.Error);
        }
        if (_api is null)
            _monitor.Log("The Stardew Access API is unavailable, so nothing can be spoken.", LogLevel.Error);

        Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "stardew-access");
        if (assembly is null)
        {
            _monitor.Log("The Stardew Access assembly wasn't found; object tracker and tile cursor are disabled.", LogLevel.Error);
            return;
        }

        Type? main = FindType(assembly, "stardew_access.MainClass");
        _config = Property(main, "Config");
        _radarEnabled = Property(_config?.PropertyType, "Radar");
        _wrapLists = Property(_config?.PropertyType, "OTWrapLists");
        _screenReader = Property(main, "ScreenReader");
        _sayExcluded = Method(_screenReader?.PropertyType, "Say", typeof(string), typeof(bool), typeof(bool));
        _spokenBuffer = Property(_screenReader?.PropertyType, "SpokenBuffer");
        _bufferCount = Property(_spokenBuffer?.PropertyType, "Count");
        _bufferItem = _spokenBuffer?.PropertyType.GetProperty("Item", AnyMember, null, null, new[] { typeof(Index) }, null);
        if (_bufferItem is null)
            LogMissing("SpokenBuffer[Index]");
        _toggleRadar = Method(FindType(assembly, "stardew_access.Commands.RadarCommands"), "RadarCommand_radar", typeof(string[]), typeof(bool));
        _tileName = Method(FindType(assembly, "stardew_access.Utils.TileInfo"), "GetNameAtTileWithBlockedOrEmptyIndication", typeof(Vector2));

        Type? tracker = FindType(assembly, "stardew_access.Features.ObjectTracker");
        _trackerInstance = Property(tracker, "Instance");
        _selectedObject = Field(tracker, "SelectedObjectGroup");
        if (tracker is not null && FindType(assembly, "stardew_access.Features.ObjectTracker+CycleType") is { } cycleType)
        {
            _cycle = Method(tracker, "Cycle", cycleType, typeof(bool), typeof(bool));
            _cycleTypes = Enum.GetValues<TrackerCycle>().Select(p => Enum.ToObject(cycleType, (int)p)).ToArray();
        }
        _scan = Method(tracker, "GetLocationObjects", typeof(bool));
        _readObject = Method(tracker, "ReadCurrentlySelectedObject", typeof(bool));
        _walkToObject = Method(tracker, "MoveToCurrentlySelectedObject");

        Type? viewer = FindType(assembly, "stardew_access.Features.TileViewer");
        _viewerInstance = Property(viewer, "Instance");
        _moveCursor = Method(viewer, "CursorMoveInput", typeof(Vector2), typeof(bool));
        _viewingTile = Method(viewer, "GetViewingTile");
        _walkToTile = Method(viewer, "StartAutoWalking");
        _stopWalkToTile = Method(viewer, "StopAutoWalking", typeof(bool));
        _viewingOffset = Field(viewer, "_viewingOffset");
        _offsetLock = Field(viewer, "_relativeOffsetLock");
        _isTileWalking = (MemberInfo?)viewer?.GetField("IsAutoWalking", AnyMember) ?? viewer?.GetProperty("IsAutoWalking", AnyMember);
        if (_isTileWalking is null)
            LogMissing("TileViewer.IsAutoWalking");

        Type? grid = FindType(assembly, "stardew_access.Features.GridMovement");
        _gridInstance = Property(grid, "Instance")?.GetMethod;
        _gridStep = Method(grid, "HandleGridMovement", typeof(int), typeof(InputButton));
        _gridMoving = Field(grid, "is_moving");
        _gridWarping = Field(grid, "is_warping");
        _gridTimer = Field(grid, "timer");
        _gridActive = Property(_config?.PropertyType, "GridMovementActive");
        _gridOverride = Property(_config?.PropertyType, "GridMovementOverrideKey");
        _gridSpeed = Property(_config?.PropertyType, "GridMovementSpeedPercent");

        PatchButtonDispatch(assembly);
    }

    /// <summary>Cache the feature singletons. Call on SaveLoaded, since the tracker loads save data when created.</summary>
    public void CacheInstances()
    {
        _tracker = Get(_trackerInstance, null);
        _viewer = Get(_viewerInstance, null);
        _grid = Call(_gridInstance, null, out object? grid) ? grid : null;
    }

    /// <summary>Add controller buttons to Stardew Access's own keybinds, in memory only.</summary>
    public void AddMenuKeys(Dictionary<string, KeybindList> additions)
    {
        object? config = Get(_config, null);
        if (config is null)
            return;

        foreach ((string name, KeybindList added) in additions)
        {
            if (added is not { IsBound: true })
                continue;

            PropertyInfo? property = config.GetType().GetProperty(name, AnyMember);
            if (property?.PropertyType != typeof(KeybindList) || Get(property, config) is not KeybindList original)
            {
                _monitor.Log($"'{name}' isn't a Stardew Access keybind; ignored.", LogLevel.Warn);
                continue;
            }

            var extended = new KeybindList(original.Keybinds.Concat(added.Keybinds).ToArray());
            _menuKeys[property] = (original, extended);
        }
        ApplyMenuKeys(config, extended: true);
    }

    private void ApplyMenuKeys(object config, bool extended)
    {
        foreach ((PropertyInfo property, var keys) in _menuKeys)
            Try(property.Name, () => property.SetValue(config, extended ? keys.Extended : keys.Original));
    }

    /// <summary>
    /// Stardew Access's features ignore SMAPI suppression: grid movement would walk on every D-pad press, and an
    /// active auto-walk would be cancelled by any A/X press. Hide the buttons we consumed from its dispatcher.
    /// </summary>
    private void PatchButtonDispatch(Assembly assembly)
    {
        MethodInfo? target = Method(FindType(assembly, "stardew_access.Features.FeatureManager"), "OnButtonPressedEvent", typeof(object), typeof(ButtonPressedEventArgs));
        if (target is null)
            return;
        Try("button dispatch patch", () => new Harmony(_harmonyId).Patch(target, prefix: new HarmonyMethod(typeof(StardewAccessBridge), nameof(BeforeButtonDispatch))));
    }

    private static bool BeforeButtonDispatch(ButtonPressedEventArgs __1)
    {
        return !IsConsumed(__1.Button);
    }

    /*********
    ** Speech
    *********/
    public void Say(string text)
    {
        if (_api is null)
            _monitor.Log(text, LogLevel.Info);
        else
            Try("Say", () => _api.Say(text, true));
    }

    /// <summary>Speak without entering the speech history, so "repeat last" skips our menu chatter.</summary>
    public void SayUntracked(string text)
    {
        if (!Call(_sayExcluded, Get(_screenReader, null), out _, text, true, true))
            Say(text);
    }

    public void RepeatLastSpeech()
    {
        object? buffer = Get(_spokenBuffer, Get(_screenReader, null));
        if (buffer is null || _bufferItem is null)
        {
            SayUntracked("Repeat is unavailable");
            return;
        }

        string? last = null;
        if (Get(_bufferCount, buffer) is int and > 0)
            Try("SpokenBuffer", () => last = _bufferItem.GetValue(buffer, new object[] { new Index(1, fromEnd: true) }) as string);
        SayUntracked(string.IsNullOrWhiteSpace(last) ? "Nothing to repeat" : last);
    }

    /*********
    ** Object tracker
    *********/
    public void CycleObjects(TrackerCycle type, bool back)
    {
        if (!EnsureSelection())
            return;
        bool wrap = Get(_wrapLists, Get(_config, null)) is true;
        if (!Call(_cycle, _tracker, out _, _cycleTypes?[(int)type], back, wrap))
            Say("Object tracker is unavailable");
    }

    public void ReadSelectedObject()
    {
        Call(_scan, _tracker, out _, false);
        if (EnsureSelection() && !Call(_readObject, _tracker, out _, false))
            Say("Object tracker is unavailable");
    }

    /// <summary>Start walking to the selected object; returns whether a path was found.</summary>
    public bool WalkToSelectedObject()
    {
        Call(_scan, _tracker, out _, false);
        if (EnsureSelection() && !Call(_walkToObject, _tracker, out _))
            Say("Auto walk is unavailable");
        return Game1.player.controller is not null;
    }

    /// <summary>The tracker's methods silently do nothing without a selection, so select or explain.</summary>
    private bool EnsureSelection()
    {
        if (_tracker is null)
        {
            Say("Object tracker is unavailable");
            return false;
        }
        if (_selectedObject?.GetValue(_tracker) is null)
        {
            Call(_scan, _tracker, out _, true);
            if (_selectedObject?.GetValue(_tracker) is null)
            {
                Say("No objects found");
                return false;
            }
        }
        return true;
    }

    /*********
    ** Tile viewer
    *********/
    public bool HasTileViewer => _viewer is not null && _moveCursor is not null && _viewingTile is not null;

    public Vector2? GetViewedTile()
    {
        return Call(_viewingTile, _viewer, out object? tile) ? tile as Vector2? : null;
    }

    public void MoveTileCursor(Point direction)
    {
        if (!Call(_moveCursor, _viewer, out _, new Vector2(direction.X * Game1.tileSize, direction.Y * Game1.tileSize), false))
            Say("Tile cursor is unavailable");
    }

    /// <summary>Put the cursor on the player's own tile. A zero offset would be the faced tile instead.</summary>
    public bool SnapTileCursorToPlayer()
    {
        bool done = false;
        Try("tile cursor reset", () =>
        {
            if (_viewer is null || _viewingOffset is null)
                return;
            _offsetLock?.SetValue(_viewer, false);
            _viewingOffset.SetValue(_viewer, Vector2.Zero);
            if (GetViewedTile() is not { } faced)
                return;
            _viewingOffset.SetValue(_viewer, (Game1.player.Tile - faced) * Game1.tileSize);
            done = true;
        });
        return done;
    }

    public string DescribeTile(Vector2 tile)
    {
        return Call(_tileName, null, out object? name, tile) && name is string text ? text : "";
    }

    public void WalkToViewedTile()
    {
        if (!Call(_walkToTile, _viewer, out _))
            Say("Auto walk is unavailable");
    }

    public void StopTileWalk()
    {
        object? walking = null;
        Try("IsAutoWalking", () => walking = _isTileWalking switch
        {
            FieldInfo field when _viewer is not null => field.GetValue(_viewer),
            PropertyInfo property when _viewer is not null => property.GetValue(_viewer),
            _ => null
        });
        if (walking is true)
            Call(_stopWalkToTile, _viewer, out _, false);
    }

    /*********
    ** Grid movement
    *********/
    /// <summary>Take the next step if the previous one finished. Mirrors GridMovement.Update, which only does this for keyboard keys.</summary>
    public void ContinueGridMovement(int direction)
    {
        if (_grid is null || _gridStep is null || _gridMoving?.GetValue(_grid) is not false || _gridWarping?.GetValue(_grid) is not false)
            return;
        object? config = Get(_config, null);
        if (Get(_gridActive, config) is not true || (Get(_gridOverride, config) as KeybindList)?.IsDown() == true)
            return;

        if (_gridTimer?.GetValue(_grid) is System.Timers.Timer timer && Get(_gridSpeed, config) is double speed)
            Try("grid speed", () => timer.Interval = (2000 - 960 * (speed / 100)) / Game1.player.getMovementSpeed());
        Call(_gridStep, _grid, out _, direction, default(InputButton));
    }

    /*********
    ** Radar
    *********/
    /// <summary>Toggle the radar and return its new state, or null if it couldn't be changed.</summary>
    public bool? ToggleRadar()
    {
        object? config = Get(_config, null);
        if (config is null)
            return null;

        // the command saves Stardew Access's config, so keep our in-memory keybinds out of the file
        ApplyMenuKeys(config, extended: false);
        bool toggled = Call(_toggleRadar, null, out _, Array.Empty<string>(), false);
        ApplyMenuKeys(config, extended: true);
        return toggled ? Get(_radarEnabled, config) as bool? : null;
    }

    /*********
    ** Reflection helpers
    *********/
    private Type? FindType(Assembly assembly, string name)
    {
        Type? type = assembly.GetType(name);
        if (type is null)
            LogMissing(name);
        return type;
    }

    private MethodInfo? Method(Type? type, string name, params Type[] parameters)
    {
        MethodInfo? method = type?.GetMethod(name, AnyMember, null, parameters, null);
        if (type is not null && method is null)
            LogMissing($"{type.Name}.{name}");
        return method;
    }

    private PropertyInfo? Property(Type? type, string name)
    {
        PropertyInfo? property = type?.GetProperty(name, AnyMember);
        if (type is not null && property is null)
            LogMissing($"{type.Name}.{name}");
        return property;
    }

    private FieldInfo? Field(Type? type, string name)
    {
        FieldInfo? field = type?.GetField(name, AnyMember);
        if (type is not null && field is null)
            LogMissing($"{type.Name}.{name}");
        return field;
    }

    private object? Get(PropertyInfo? property, object? target)
    {
        if (property?.GetMethod is not { } getter)
            return null;
        return Call(getter, target, out object? value) ? value : null;
    }

    private bool Call(MethodInfo? method, object? target, out object? result, params object?[] args)
    {
        result = null;
        if (method is null || (target is null && !method.IsStatic))
            return false;

        object? value = null;
        bool success = Try(method.Name, () => value = method.Invoke(target, args));
        result = value;
        return success;
    }

    private bool Try(string name, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            Exception cause = ex is TargetInvocationException { InnerException: { } inner } ? inner : ex;
            _monitor.Log($"Stardew Access call '{name}' failed: {cause}", _loggedErrors.Add(name) ? LogLevel.Warn : LogLevel.Trace);
            return false;
        }
    }

    private void LogMissing(string member)
    {
        _monitor.Log($"Stardew Access member '{member}' wasn't found; the related feature is disabled.", LogLevel.Warn);
    }
}
