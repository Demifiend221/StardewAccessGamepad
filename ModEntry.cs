using StardewAccessGamepad.Modules;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace StardewAccessGamepad;

public sealed class ModEntry : Mod
{
    public override void Entry(IModHelper helper)
    {
        var config = helper.ReadConfig<ModConfig>();
        var bridge = new StardewAccessBridge(helper, this.Monitor, this.ModManifest.UniqueID);
        var status = new PlayerStatus(bridge);
        var timeSpeed = new TimeSpeedBridge(helper.ModRegistry, this.Monitor);
        var autoMelee = new AutoMeleeBridge(helper.ModRegistry, this.Monitor);
        var easyFishing = new EasyFishingBridge(helper.ModRegistry, this.Monitor, this.ModManifest.UniqueID);
        var router = new InputRouter(
            helper, config, status,
            new QuickInfoModule(config.QuickInfo, config.HoldMilliseconds, status),
            new ObjectTrackerModule(config.ObjectTracker, bridge),
            new TileViewerModule(config.TileBrowser, config.TileActions, bridge),
            new GridMovementModule(bridge),
            new AudioQuickMenuModule(config.QuickMenu, bridge, status, timeSpeed, autoMelee, easyFishing));

        config.StardewAccessMenuKeys.TryGetValue("PrimaryInfoKey", out KeybindList? infoKey);
        var menus = new MenuNarrationModule(infoKey ?? new KeybindList(), bridge);

        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            bridge.Initialize(router.IsConsumed);
            timeSpeed.Initialize();
            autoMelee.Initialize();
            easyFishing.Initialize();
            bridge.AddMenuKeys(config.StardewAccessMenuKeys);
        };
        helper.Events.GameLoop.SaveLoaded += (_, _) => bridge.CacheInstances();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => router.Reset();
        helper.Events.Input.ButtonsChanged += router.OnButtonsChanged;
        helper.Events.GameLoop.UpdateTicked += router.OnUpdateTicked;
        helper.Events.GameLoop.UpdateTicked += (_, _) => menus.Update(helper.Input);
    }
}
