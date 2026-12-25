# Stardew Access Gamepad

by Demifiend221

Play Stardew Valley with Stardew Access on an Xbox-style controller. This is an unofficial companion to Stardew Access. It does not replace it.

## What you need

1. Stardew Valley 1.6.15 or later, on PC.
2. SMAPI 4.5.1 or later, from smapi.io.
3. Stardew Access 1.7.0-beta.2 or later, working with your screen reader. It needs Project Fluent, which needs Kokoro. If you already play with Stardew Access, you have these.
4. Optional: TimeSpeed, AutoMeleeAttack and Eidee Easy Fishing. If you have any of these, you can control them from the quick menu.

This version was tested with Stardew Access 1.7.0-beta.2. It does not work with older versions. It uses internal parts of Stardew Access, so a newer version may need an update to this mod.

## How to install

Download the newest StardewAccessGamepad zip from the [releases page](../../releases/latest).

1. Close the game.
2. Open your Stardew Valley folder, then the Mods folder inside it.
3. Extract the zip file there. You should end up with a folder called StardewAccessGamepad inside Mods, with StardewAccessGamepad.dll and manifest.json directly inside it.
4. Connect your controller, then start the game through SMAPI as usual.

- To update, extract the new version over the old one. Your settings are kept.
- To uninstall, delete the StardewAccessGamepad folder.

## Controls while walking around

These work at any time while you can move.

- D-pad: walk one tile at a time. The first press in a new direction only turns you. Hold to keep walking.
- Left stick: walk freely.
- Right stick: browse the tiles around you. Hold to keep going. The cursor returns to the tile in front of you when you move or turn.
- Tap left stick (L3): turn the object tracker on or off.
- Hold left stick (L3) for half a second: hear your health, stamina, time and money together.
- Tap right stick (R3): turn tile actions on or off.
- Hold right stick (R3) for half a second: open the quick menu.

All other buttons do what they normally do in the game.

## Quick information

Hold LB, then press a face button. This also works while you are walking, and while the object tracker or tile actions are on.

- LB and A: health and stamina.
- LB and B: time, day and season.
- LB and X: money.
- LB and Y: your coordinates, such as "70, 25".

- You can keep holding LB and press several of them.
- A quick tap of LB still switches to the previous toolbar row. It happens when you let go of the button. RB switches to the next row, as usual.

## Object tracker

Tap L3 to turn it on. You will hear "Object Tracker On".

- Left stick up or down: previous or next category.
- Left stick left or right: previous or next object in the category. Objects with the same name are grouped, and you hear how many there are.
- LB or RB: previous or next object with the same name. For example, select Chest with the left stick, then press RB to go through each chest. You hear its position and its number, such as "2 of 3".
- A: hear the selected object's name, direction and distance.
- X: walk to the selected object. This also turns the tracker off, so your buttons work normally when you arrive. Move the left stick to cancel the walk.
- B, or tap L3: turn the tracker off.

You can still walk with the D-pad while the tracker is on.

## Tile actions

Browse to a tile with the right stick, then tap R3. You will hear "Tile Actions On". The face buttons now act on that tile.

- A: interact with the tile, such as opening a chest or talking to someone. If it is out of reach, you walk there instead.
- X: use the tool or item you are holding on the tile. You must be directly beside it, not diagonal.
- Y: bring the cursor back to where you are standing.
- B, or tap R3: turn tile actions off.

The object tracker and tile actions are never on together. Turning one on turns the other off.

## Quick menu

Hold R3 to open it. Your character cannot move while it is open, but time keeps passing.

- D-pad or left stick, up and down: move through the list.
- A: choose an item.
- B, or press R3: close.

The items are:
1. Health, stamina, time and money.
2. Time, day and season.
3. Location and coordinates.
4. Repeat last narration.
5. Toggle radar.
6. Freeze time. This needs the TimeSpeed mod.
7. Toggle auto melee. This needs the AutoMeleeAttack mod.
8. Toggle easy fishing. This needs the Eidee Easy Fishing mod. When it is off, fishing works as in the normal game.

- The list wraps around, so press up once to reach the last item.
- If you do not have the mod for an item, you hear that it is unavailable, and nothing changes.
- Auto melee and easy fishing are on again each time you start the game.

## In the game's own menus

The normal controller buttons work. Two are added:

- R3: the Stardew Access information key, the same as C on the keyboard.
- Hold L3 for half a second: hear your health, stamina, time and money.

- When creating a character, use D-pad left and right to move between items. This is part of Stardew Access.
- When the game asks for a name, such as for an animal, press A on the text box to open the on-screen keyboard. Stardew Access reads each letter.

## Community center, museum and geodes

Community center: press A at a note, choose a bundle with the D-pad, and press A to open it. You hear what it needs.
1. Move to an item with the D-pad. You hear whether it can be donated. Press A to pick it up.
2. Press RT to jump to the first empty donation slot, then press A to donate.
3. Press LT to go back to your items. If you still hold some, press A to put them back.

- Press R3 to hear what the bundle still needs. Press B to go back to the list of bundles.
- If an amount is split over several stacks, donate them one after the other into the same slot.
- When a reward is ready, press down from the lowest bundles until you hear "Collect rewards", then press A.

Museum: talk to Gunther from the front of his counter and choose to donate. Move to an item that says "Donatable" and press R3 to donate it directly. To choose its place yourself, press A, move with the D-pad, and press A again. If R3 does nothing, press it again.

Geodes: talk to Clint from the front of his counter and choose Process Geodes. Move to a geode and press A, go up until you hear "Place geode here", and press A. Press A again for the next one. To leave, put any remaining geodes in an empty slot with A, then press B.

## Changing the buttons

Start the game once with the mod installed. This creates a file called config.json in the StardewAccessGamepad folder. Close the game, open the file in Notepad, make your changes, save, and start the game again.

Button names: ControllerA, ControllerB, ControllerX, ControllerY, ControllerStart, ControllerBack, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger, LeftStick, RightStick, DPadUp, DPadDown, DPadLeft, DPadRight, LeftThumbstickUp, RightThumbstickUp, and the same with Down, Left and Right.

- LeftStick and RightStick mean clicking the stick. The Thumbstick names mean pushing it in a direction.
- Use a plus sign for buttons pressed together, such as "LeftShoulder + ControllerA".
- Use a comma for alternatives, such as "DPadUp, LeftThumbstickUp".
- Use "None" to turn a button off.

HoldMilliseconds sets how long a hold takes. The default is 500, which is half a second.

If something goes wrong, delete config.json. The mod creates a new one with the default settings.

To change how fast you walk when holding the D-pad, change GridMovementSpeedPercent in the config.json of Stardew Access.

## Known limits

- Typing your name when creating a character may still need a keyboard.
- The D-pad for grid walking cannot be changed, because it is built into Stardew Access.
- The messages added by this mod are in English only.

## If something does not work

- No speech at all: check that Stardew Access works on its own first.
- The D-pad does not move one tile at a time: grid movement may be off. Press I on the keyboard to turn it on.
- Buttons do nothing: check that the game detects your controller. If you use Steam Input, make sure it acts as a gamepad and not as a keyboard and mouse.

To report a problem, upload your log at smapi.io/log and share the link, along with what you pressed and what you expected.

## Changes

### 1.4.1

- SMAPI now tells you when a new version of this mod is available.

### 1.4.0

- Community center bundles are now read when you use a controller: what is needed, your items, the donation slots, and the result.
- You are now told when B does not close a menu because you are still holding an item.

### 1.3.0

- Added quick information: hold LB and press A, B, X or Y.
- Tapping L3 turns the object tracker on or off again, and holding it reads your health, stamina, time and money.

### 1.2.0

- Tapping L3 now reads your coordinates. Hold L3 to turn the object tracker on or off.
- Health, stamina, time and money moved to the top of the quick menu. In menus, you can still hold L3 to hear them.
- Added switches for auto melee and easy fishing to the quick menu.

### 1.1.0

- Added LB and RB to the object tracker, to go through objects with the same name.
- Updated for Stardew Access 1.7.0-beta.2, which is now required.
- Removed the LB and RB buttons for character creation, because Stardew Access now supports the D-pad there.

### 1.0.0

First version.

## Thanks

- Stardew Access is made by Mohammad Shoaib Khan, Katalina Tudela and contributors.
- TimeSpeed is made by cantorsdust and Pathoschild. AutoMeleeAttack is made by Siweipancc. Eidee Easy Fishing is made by EideeHi.
