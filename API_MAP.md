# API_MAP: stardew-access 1.7.0-beta.1 (for StardewAccessGamepad)
**Changed in 1.7.0-beta.2 (our minimum; `./stardew-access` still holds beta.1):**
- `Cycle(bool, bool, bool)` is now `Cycle(ObjectTracker.CycleType cycleType, bool back, bool wrapAround)`; nested enum CATEGORY=0, OBJECT_GROUP=1, IN_GROUP=2 (same name).
- Field `SelectedObject` is now `SelectedObjectGroup` (string?), plus `int? SelectedObjectIndex` within the group.
- Config: OTCycleUp/DownObject renamed to OTCycleUp/DownObjectGroup; new OTCycleUp/DownInGroup. CharacterCreationMenu Next/Previous/Slider keys removed (left stick and D-pad work natively). The on-screen keyboard is narrated.
- JunimoNoteMenu: the bundle list is narrated on hover, but the bundle page only by keyboard keys (I, C, V, P, Back), so `MenuNarrationModule` reads it for controllers. Museum: PrimaryInfoKey donates the hovered item directly (checked while drawing, so a press can be missed if the frame is skipped).
**Source of truth: `stardew-access/` is a COMPILED RELEASE, not source.** Everything here was read from the IL of `stardew-access/stardew-access.dll` with Mono.Cecil; it is byte-identical to the installed `Mods/stardew-access` DLL. No .cs files exist (and the .pdb is from 2023, stale), so citations are `Type::Method @IL offset`, not file:line. "Vanilla"/"SMAPI" facts come from the installed game 1.6.15.24356 / SMAPI 4.5.1 DLLs. Nothing was run in-game.

## 1. Build / manifest
- TFM `net6.0` (TargetFrameworkAttribute). Compiled against SMAPI 4.3.2, 0Harmony 2.2.2, game 1.6.15. Nullable enabled (NullableContext 1). ModBuildConfig version and .csproj: not recoverable.
- manifest: UniqueID `shoaib.stardewaccess`; Version `1.7.0-beta.1`; MinimumApiVersion `4.3.0`; MinimumGameVersion `1.6.15`; needs `Shockah.ProjectFluent` >= 2.0.0. EntryDll `stardew-access.dll`.
- Game path: `C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley` (SMAPI installed). Only .NET SDK present: 8.0.428 (can target net6.0).

## 2. Public API
`stardew_access.IStardewAccessApi` (public), implemented by `stardew_access.API` (public). `MainClass.GetApi()` returns `new API()`: use `Helper.ModRegistry.GetApi<IStardewAccessApi>("shoaib.stardewaccess")` in GameLaunched or later. Own interface may be a subset with exact signatures:
```csharp
bool Say(string text, bool interrupt);
bool SayWithChecker(string text, bool interrupt, string? customQuery = null);
bool SayWithMenuChecker(string text, bool interrupt, string? customQuery = null);
bool SayWithChatChecker(string text, bool interrupt);
bool SayWithTileQuery(string text, int x, int y, bool interrupt);
bool TranslateAndSay(string translationKey, bool interrupt, object? translationTokens = null, string translationCategory = "Default", bool disableTranslationWarnings = false);
bool TranslateAndSayWithChecker(string translationKey, bool interrupt, object? translationTokens = null, string translationCategory = "Default", string? customQuery = null, bool disableTranslationWarnings = false);
bool TranslateAndSayWithMenuChecker(string translationKey, bool interrupt, object? translationTokens = null, string translationCategory = "Menu", string? customQuery = null, bool disableTranslationWarnings = false);
string Translate(string translationKey, object? tokens = null, string translationCategory = "Default", bool disableWarning = false);
string? GetNameAtTile(Vector2 tile);                                  // tile coords, null if nothing
(string? name, string? category) GetNameWithCategoryNameAtTile(Vector2 tile);
Dictionary<Vector2,(string name,string category)> SearchNearbyTiles(Vector2 center, int limit);   // also SearchLocation()
void SimulateLeftClick(); void SimulateRightClick();                  // BROKEN for us, see Gotchas 1
string PrevMenuQueryText {get;set;}  // also MenuPrefixText, MenuSuffixText, MenuPrefixNoQueryText, MenuSuffixNoQueryText
KeybindList PrimaryInfoKey {get;}    // read-only getters too: Left/RightClickMainKey, ReadTileKey, TileCursor*Key, ...
```
- `Say` always speaks (returns false if blank text or config TTS off). `^` becomes newline. **Use `Say(text, true)` for our mod.**
- Checker variants are dedupe filters: they return false and stay SILENT if the query (customQuery ?? text) equals the previous one. WithChecker uses prevText; MenuChecker uses prevMenuText + prefix/suffix; ChatChecker, TileQuery have their own.
- Repeat last speech / history: NOT in the API; see section 6.

## 3. Reaching internals
Assembly: `AppDomain` assembly named `stardew-access`, or `api.GetType().Assembly` ONLY if unproxied (Pintail proxies it, so search AppDomain).
- `public class stardew_access.MainClass : Mod`; static props (all `internal static`): `Config` (get throws InvalidOperationException if null; type `internal stardew_access.ModConfig`), `ModHelper`, `ScreenReader` (`public interface ScreenReader.IScreenReader`; lazily built).
- `public stardew_access.Features.FeatureManager`: `private static readonly List<FeatureBase> AllFeatures`, dispatch order: KonamiCode, PlayerTriggered, ReadTile, TileViewer, GridMovement, ObjectTracker, GameStateNarrator, Warnings, Radar. `OnButtonPressed` returning true stops the later features.
- Every feature: `public static X Instance {get;}`, lazy, never null. `TileViewer`, `ObjectTracker`, `GridMovement`, `ReadTile`, `Radar` are `internal` classes in `stardew_access.Features`; `PlayerTriggered` is public. ObjectTracker's constructor calls LoadFavorites: resolve Types/MethodInfos on GameLaunched but fetch `Instance` on SaveLoaded. Singletons are not replaced afterwards, so caching is safe.
- Flags needed: Instance|Static|Public|NonPublic. `MethodInfo.Invoke` needs ALL args (defaults are not applied).

## 4. Object Tracker: `stardew_access.Features.ObjectTracker.Instance`
| Need | Member (instance) |
|---|---|
| cycle | `private void Cycle(bool cycleCategories, bool back = false, bool wrapAround = false)`: prev category (true,true,wrap), next category (true,false,wrap), prev object (false,true,wrap), next object (false,false,wrap). wrap = Config.OTWrapLists. Speaks result plus "End/Start of list". |
| rescan | `internal void GetLocationObjects(bool resetFocus = true)`; silent unless map is empty ("No objects found") |
| read | `private void ReadCurrentlySelectedObject(bool readTileOnly = false)`: name, direction, distance, coords; true = coords only |
| walk | `private void MoveToCurrentlySelectedObject()`: speaks "Moving to x-y" or "Could not find path to object." |
| state | `internal string? SelectedCategory, SelectedObject (fields); internal Vector2? SelectedCoordinates` (set by favourites; overrides object when non-null); `private Pathfinder? pathfinder`; `private bool SortByProximity` |
- Handler: `internal void HandleKeys(object, ButtonsChangedEventArgs)`, called from OnButtonsChanged only if `Context.IsPlayerFree`. It is all `KeybindList.JustPressed()`, so do not call it; call the methods above, copying it: **Cycle: no rescan. Read / Walk / sort toggle: call `GetLocationObjects(false)` first.**
- `Cycle` and `Read` return SILENTLY if there is no valid selection (trackedObjects, SelectedCategory or SelectedObject null). Before Cycle, if SelectedObject is null call `GetLocationObjects(true)`; if still null, say so ourselves.
- Scans run automatically on DayStarted, Warped (reset focus), after a walk, and in `Tick()` every 5 ticks while OTAutoRefreshing.
- **Focus loss:** the auto-refresh (`Tick`, on detected changes) and the post-walk rescan pass `SortByProximity` as `resetFocus`, so with proximity sort on, the selection jumps to the category's first object. That is stardew-access behaviour, not our bug.
- Sort toggle is inline: flip `SortByProximity`, then `GetLocationObjects(false)`.
- Pathfinding: `public stardew_access.Utils.Pathfinder` has `public bool IsActive`, `internal void StopPathfinding()`. It sets vanilla `Game1.player.controller` (vanilla ticks it) plus 1s retry timers (max 5). On stop/arrival it faces the target, reads the object and rescans.
- **Cancel from our mod:** if `pathfinder?.IsActive == true` invoke `pathfinder.StopPathfinding()`. (`ObjectTracker.StopPathfinding(Vector2?)` is only the callback; do not call.) `pathfinder` is replaced on each walk: cache the FieldInfo, not the value.
- Built-in cancels (`OnButtonPressed`, runs on ANY button press while active): OTCancelAutoWalking (Escape); movement keys or left stick beyond 0.2; use-tool (gamepad X down; also swings tool); action (gamepad A down; also acts). D-pad does NOT cancel. Losing IsPlayerFree also stops it (`Update`).

## 5. Tile Viewer: `stardew_access.Features.TileViewer.Instance`
| Need | Member (instance) |
|---|---|
| move + read | `private void CursorMoveInput(Vector2 delta, bool precise = false)`: delta in PIXELS (one tile = +/-64); speaks "name, x, y" (or blocked/empty). At map edge it does nothing, silently. |
| position | `public Vector2 GetViewingTile()` (absolute tile); `public Vector2 GetTileCursorPosition()` (absolute pixels) |
| walk to tile | `private void StartAutoWalking()` (speaks); `public void StopAutoWalking(bool wasForced = false)` (true = says "Stopped moving"); `public bool IsAutoWalking` |
- State: `private Vector2 _viewingOffset` (pixels, relative to player centre + 64px in facing direction). If `private bool _relativeOffsetLock`: `private Vector2 _relativeOffsetLockPosition` (pixels, relative to player centre only) is used instead.
- **Zero offset = the FACING tile, not the player's own tile.** No reset or read-only method exists. Snap back: set `_viewingOffset = Vector2.Zero` (and `_relativeOffsetLock = false`). To start on the player's tile set the offset to minus the facing vector*64. Read: `api.GetNameAtTile(GetViewingTile())`, or better the same text the viewer uses: `public static string stardew_access.Utils.TileInfo.GetNameAtTileWithBlockedOrEmptyIndication(Vector2 tile)`.
- `Update` (each tick while IsPlayerFree): if player position OR facing changed, `_viewingOffset` resets to zero (lock on = survives, follows player). If Config.SnapMouse (default true) it calls `Game1.setMousePosition` onto the cursor every tick (only if window focused, on screen, not over HUD). So faceDirection() moves/reset the cursor: save GetViewingTile() first.
- Held-key repeat (200 ms) is tied to TileCursor*Key.IsDown(); we need our own repeat.
- **There is no "click the viewed tile" feature in the world.** In-world: Ctrl+Enter = AutoWalkToTileKey -> StartAutoWalking; Shift+Enter = OpenTileInfoMenuKey -> `Game1.activeClickableMenu = new TileInfoMenu((int)x,(int)y)` (`public stardew_access.Features.TileInfoMenu(int tileX, int tileY)`; marking/labels menu). Left/RightClickMainKey (Ctrl/Shift+Enter) and `[` `]` act only in menus/minigames: `FeatureManager.OnButtonPressedEvent` -> `internal static bool stardew_access.Utils.MouseUtils.SimulateMouseClicks(Action<int,int>? left, Action<int,int>? right)` -> `activeClickableMenu.receiveLeftClick/receiveRightClick(Game1.getMouseX(true), getMouseY(true), true)`. It does not move the mouse.
- To act on the viewed tile ourselves (vanilla, public static): interact = `Game1.tryToCheckAt(tile, Game1.player)` (within 1 tile only; turns the player); tool = face the tile, then `Game1.pressUseToolButton()`. With a gamepad button held, vanilla `GetToolLocation` ignores the mouse and uses the FACING tile, so diagonal/remote tiles cannot be targeted by mouse snap. For farther tiles: StartAutoWalking.
- During tile auto-walk, left stick / A / X stop it, and every other button except triggers and shoulders is Suppressed by stardew-access.

## 6. Status reads: ALL INLINE in `PlayerTriggered.OnButtonPressed` (no callable methods; key-gated)
Best: `api.TranslateAndSay(key, true, tokens)` with an anonymous object, or own text from Game1. Helper: `internal class stardew_access.Utils.CurrentPlayer`, public static getters (reflection needed; Game1 is simpler).
| Item | key / tokens | CurrentPlayer |
|---|---|---|
| time | `feature-speak_time_and_season` {time_of_day, day, date, season} | string TimeOfDay, Day, Season; int Date |
| health | `feature-speak_health_n_stamina-in_normal_format` {health, stamina} (`-in_percentage_format`) | int CurrentHealth, CurrentStamina, PercentHealth, PercentStamina |
| money | `feature-speak_money` {money} | int Money |
| position | `feature-speak_position` {verbose_coordinates (0/1), x_pos, y_pos} | int PositionX, PositionY; Vector2 Position, FacingTile (tiles) |
| location | says `Game1.currentLocation.DisplayName` | |
- Repeat last: `IScreenReader.SpokenBuffer` (public prop, `public Utils.BoundedQueue<string>`, size 20, duplicates not allowed); handler does `Say(SpokenBuffer[^n], true, excludeFromBuffer: true)`, n growing on repeated presses within 500 ms. Reflect: `MainClass.ScreenReader` -> `SpokenBuffer` -> `Item[System.Index]`, `Count`. Guard Count == 0. Our own api.Say calls ARE added to the buffer: capture the text before announcing menu items, or call `IScreenReader.Say(string, bool, bool excludeFromBuffer)` with true for menu chatter.
- Read facing / standing tile: `ReadTile.Instance`, `public void Run(bool manuallyTriggered = false, bool playersPosition = false)`; facing (true,false), standing (true,true). `public Pause()/Resume()/PauseUntil(int time = 2500)` control auto reading. Silent if the tile is empty.
- Radar: no hotkey, only console command. State is `bool ModConfig.Radar {get;set;}` (default false), polled by Radar.Update. Toggle = `public static void stardew_access.Commands.RadarCommands.RadarCommand_radar(string[] args, bool fromChatBox = false)`: flips, WriteConfig, only LOGS, so speak the new value of Config.Radar. Setting the property directly works too (not saved).

## 7. Existing gamepad handling and chord conflicts
- **No controller button in any ModConfig default.** All KeybindLists, so users may add buttons in stardew-access's own config.json. `MainClass.Entry` calls `Game1.options.setGamepadMode("force_on")`.
- **GridMovement (default on) hard-codes D-pad**: `GridMovement.OnButtonPressed` moves/turns the player on DPad presses via e.Button and never checks e.IsSuppressed(), so our Suppress does NOT stop it: LT+DPad and Tile Cursor DPad would also move the player (and reset the tile cursor). Skipped only if: a menu is open, !CanPlayerMove, GridMovementOverrideKey.IsDown(), or !GridMovementActive. Best fix: Harmony prefix on `GridMovement.OnButtonPressed` returning false (set `__result=false`) while our chord/mode/menu owns the D-pad. Alternative: temporarily set `Config.GridMovementActive=false` (risk: any WriteConfig, e.g. radar toggle, persists it).
- D-pad grid movement is one step per press: `Update` repeats via `LastGridMovementButtonPressed` (InputButton, can't hold a pad button). Repeat it ourselves: when `is_moving`/`is_warping` (private bool) are false, set `timer.Interval`, then `private void HandleGridMovement(int direction, InputButton)`; first press in a new direction only turns. Left stick is not matched: free vanilla movement.
- Vanilla LT/RT cycle the toolbar row slot; R3 opens the chat box (`Game1.UpdateChatBox`); Start = game menu, Back = journal (general knowledge, not checked in IL); X tool; A action. All must be suppressed when consumed.
- Suppress callers in stardew-access: GridMovement, KonamiCode (code sequence only), ObjectTracker, TileViewer.

## 8. Other features useful without a keyboard (ModConfig property = default)
- Grid: ToggleGridMovementKey=I (flips GridMovementActive), GridMovementOverrideKey=LeftControl, GridMovementTilesPerStep=1, GridMovementDelayAfterFirstStep=300, GridMovementSpeedPercent=100.
- Tile: ReadTileKey=J, ReadStandingTileKey=LeftAlt+J, ToggleRelativeCursorLockKey=L.
- Menus: PrimaryInfoKey=C (carpenter, museum, shipping, quest log, skills, animal/pond query, ...), ManualReadDialogKey=R, LeftClickMainKey=LeftControl+Enter, RightClickMainKey=LeftShift+Enter, alternates `OemOpenBrackets`/`OemCloseBrackets`, SnapToFirstInventorySlotKey=I, SnapToFirstSecondaryInventorySlotKey=LeftShift+I, CraftingMenuCycleThroughRecipesKey=C, BundleMenu{Ingredients=I, InventoryItems=C, PurchaseButton=P, IngredientsInputSlot=V, BackButton=Back}Key, CharacterCreationMenu{Next=Right, Previous=Left, SliderIncrease=Up, SliderDecrease=Down}Key.
- These are polled inline with JustPressed in draw patches (no methods). To expose one on a controller, append a controller binding to the live KeybindList property by reflection: `KeybindList.Parse(old + ", LeftStick")`; setters are public on the internal ModConfig.
- Placement in carpenter/animal menus: TileViewer cursor works there (`internal static bool IsInMenuBuilderViewport()`), so CursorMoveInput applies while a menu is open.
- Fishing: MaximumFishingDifficulty=999, FixFishingMotionType=999 (no change); bobber audio is automatic. Warnings (health/stamina/time) automatic, `Warning`=true. OTSortByProximity=true by default (shipped config.json says false), OTWrapLists=false, OTAutoRefreshing=true, SnapMouse=true, VerboseCoordinates=true.

## Gotchas
1. `api.SimulateLeftClick/RightClick()` only fire if the stardew-access click KEY was JustPressed (they route through SimulateMouseClicks) and do nothing in the world. In menus call `receiveLeftClick(Game1.getMouseX(true), Game1.getMouseY(true))` directly.
2. Suppressing LT kills chord detection: from the next tick SMAPI reports a suppressed button as not down, so `KeybindList("LeftTrigger + DPadUp").JustPressed()` never fires. Track the modifier as `Input.IsDown(b) || Input.IsSuppressed(b)`; IsSuppressed stays true until physical release. ButtonReleased fires the tick after Suppress, not on physical release.
3. SMAPI order per tick: ButtonsChanged, then ButtonPressed, then UpdateTicking, then suppressions apply, then game update. stardew-access's handlers run before ours at equal priority (dependency loads first). Starting an auto-walk inside ButtonsChanged on LT+X (or X/A in tile mode) means ObjectTracker.OnButtonPressed then sees X down in the same tick: it cancels the walk AND swings the tool. Suppress, then start the walk in the next UpdateTicked.
4. Do not call the checker variants for status reads: repeats are silent.
5. Handlers above ignore IsPlayerFree when invoked directly (Cycle, CursorMoveInput, StartAutoWalking): gate them ourselves.
6. `ModConfig.OTRememberPosition` is exposed but never read by features.
