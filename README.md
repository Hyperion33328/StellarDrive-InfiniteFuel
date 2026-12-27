# Hyperion – Infinite Fuel v0.2.0

Keep your oxygen and ethanol tanks full during flight. Connect two empty tanks to separate inputs on a chemical thruster and Hyperion can assign the fuels automatically. You can also choose the fuel for an empty connected line from the F7 panel.

- F8 toggles infinite fuel. It starts enabled.
- F7 opens the control panel. With it open, F6 toggles automatic fuel assignment.
- Use the left and right arrows to select a line. Ctrl+O selects oxygen and Ctrl+E selects ethanol.

Requires MelonLoader. Tested in single-player on Windows. Disconnected tanks are outside the system. Back up your save before use.

## Installation

1. Install MelonLoader and close StellarDrive Demo.
2. Download InfiniteFuel.dll from the [latest release](https://github.com/Hyperion33328/StellarDrive-InfiniteFuel/releases/latest).
3. Place it directly in the game's Mods folder, replacing the earlier DLL if present.
4. Launch a solo world and press F7.

## First flight

Connect two empty tanks to the two separate fluid ports on one chemical thruster, one line per tank. No intake or distiller is needed for this test. Wait a second with simulation running. Open the F7 panel and check for one oxygen and one ethanol line. Fire the thruster, turn F8 off to watch fuel fall, then back on. If the lines never appear, reconnect a pipe and check MelonLoader/Latest.log for Infinite Fuel or Auto-fill errors.

## Controls

- F8 turns all filling on or off. Both refill and automatic assignment start on each launch.
- F7 shows or hides the keyboard panel. The displayed percentage is for the entire line, including connected pipe capacity, and can differ from a tank gauge.
- F6 switches automatic assignment on or off while the panel is open. Turn it off before attaching tanks to choose fuels manually.
- Left and right select a tank line with the panel open. Read the ship and first tank ID before choosing. Ctrl+O fills an empty line with oxygen and Ctrl+E with ethanol. Requires F8 enabled. Avoid pressing shortcuts in chat.
- A line can include multiple tanks. A manual choice with automatic assignment on can also determine the other fuel for its paired line.

## What the mod can infer

The two thruster sockets accept either order. On two empty lines the mod assigns opposite fuels. With one supplied line it chooses the missing fuel. Pumps and valves link the fuel choices while the game still controls transfer. An empty line must have a connected tank. Disconnected tanks are invisible. Unrecognised machinery can stop automatic selection. Conflicting networks or other fluids block new assignments. The original refill still applies to existing oxygen and ethanol tanks throughout the local simulation. The mod cannot read the player's intention for a multipurpose line.

To roll back, close the game, replace the DLL with your backup and load the original save. The public v0.1.0 is at https://github.com/Hyperion33328/StellarDrive-InfiniteFuel/releases/tag/v0.1.0

## Build

Compile InfiniteFuel.cs as a C# library with Mono. Reference MelonLoader (net35), 0Harmony, Ships, Ships.Interface, UnityEngine.CoreModule, UnityEngine.IMGUIModule and WorldTracking.Interface from your installation. Keep game and loader libraries out of this repository.

Created by Hyperion33328 with ChatGPT assistance. MIT licence.
